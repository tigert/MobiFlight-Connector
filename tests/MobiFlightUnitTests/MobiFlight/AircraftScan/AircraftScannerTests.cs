using MobiFlight.AircraftScan;

namespace MobiFlightUnitTests.MobiFlight.AircraftScan
{
    [TestClass]
    public class AircraftScannerTests
    {
        // Default timing: settling until 0.5 s, hands off until 2.5 s, then listening
        private const double ListeningStart = 2.5;

        #region Phases

        [TestMethod]
        [DataRow(0, AircraftScanPhase.Settling)]
        [DataRow(0.49, AircraftScanPhase.Settling)]
        [DataRow(0.5, AircraftScanPhase.HandsOff)]
        [DataRow(2.49, AircraftScanPhase.HandsOff)]
        [DataRow(2.5, AircraftScanPhase.Listening)]
        [DataRow(60, AircraftScanPhase.Listening)]
        public void GetPhase_ShouldFollowElapsedTime(double seconds, AircraftScanPhase expected)
        {
            // Arrange
            var start = TimeSpan.FromMinutes(5);
            var scanner = new AircraftScanner(start);

            // Act
            var phase = scanner.GetPhase(start + TimeSpan.FromSeconds(seconds));

            // Assert
            Assert.AreEqual(expected, phase);
        }

        #endregion

        #region Detection

        [TestMethod]
        public void GetCandidates_ShouldBeEmpty_WhenNothingChanged()
        {
            // Arrange
            var scanner = new AircraftScanner(TimeSpan.Zero);

            // Act
            var candidates = scanner.GetCandidates();

            // Assert
            Assert.IsEmpty(candidates);
        }

        [TestMethod]
        public void Process_ShouldFindQuietVariable_WhenItChangesOnce()
        {
            // Arrange
            var trace = Change("FUEL_PUMP_1", 4, 1.0);

            // Act
            var candidates = Scan(trace);

            // Assert
            var expected = new AircraftScanCandidate("FUEL_PUMP_1", 1.0, true, 1, TimeSpan.FromSeconds(4));
            Assert.AreEqual(expected, candidates.Single());
        }

        [TestMethod]
        public void Process_ShouldKeepTextValues()
        {
            // Arrange
            var trace = Change("DISPLAY_LINE", 4, "FUEL LOW");

            // Act
            var candidates = Scan(trace);

            // Assert
            Assert.AreEqual("FUEL LOW", candidates.Single().LastValue);
        }

        [TestMethod]
        public void Process_ShouldIgnoreFirstValues_WhenSourceSettles()
        {
            // Arrange
            var trace = Enumerable.Range(0, 300).SelectMany(i => Change($"EVENT_{i}", 0.1, 0.0));

            // Act
            var candidates = Scan(trace);

            // Assert
            Assert.IsEmpty(candidates);
        }

        [TestMethod]
        [DataRow(1)]
        [DataRow(5)]
        [DataRow(30)]
        [DataRow(60)]
        public void Process_ShouldIgnoreSteadyNoise(int changesPerSecond)
        {
            // Arrange
            var trace = Noise("ENGINE_RPM", changesPerSecond, 0, 30);

            // Act
            var candidates = Scan(trace);

            // Assert
            Assert.IsEmpty(candidates);
        }

        [TestMethod]
        public void Process_ShouldFindControl_WhenOtherVariablesAreNoisy()
        {
            // Arrange
            var trace = Noise("ENGINE_RPM", 30, 0, 10)
                .Concat(Noise("AIRSPEED", 7, 0, 10))
                .Concat(Change("STROBE_LIGHT", 5, 1.0));

            // Act
            var candidates = Scan(trace);

            // Assert
            Assert.AreEqual("STROBE_LIGHT", candidates.Single().Name);
        }

        [TestMethod]
        public void Process_ShouldFindNoisyVariable_WhenItGetsMuchFaster()
        {
            // Arrange
            var trace = Noise("HEADING_KNOB", 1, 0, 5).Concat(Noise("HEADING_KNOB", 20, 5, 6));

            // Act
            var candidate = Scan(trace).Single();

            // Assert
            Assert.AreEqual("HEADING_KNOB", candidate.Name);
            Assert.IsFalse(candidate.IsQuiet);
        }

        [TestMethod]
        public void Process_ShouldAcceptTimeThatGoesBack()
        {
            // Arrange
            var scanner = new AircraftScanner(TimeSpan.Zero);

            // Act
            scanner.Process(new AircraftChange("SWITCH", 1.0, TimeSpan.FromSeconds(5)));
            scanner.Process(new AircraftChange("SWITCH", 0.0, TimeSpan.FromSeconds(4)));

            // Assert
            Assert.AreEqual(1, scanner.GetCandidates().Single().Movements);
        }

        [TestMethod]
        public void Process_ShouldThrow_WhenChangeIsNull()
        {
            // Arrange
            var scanner = new AircraftScanner(TimeSpan.Zero);

            // Act & Assert
            Assert.ThrowsExactly<ArgumentNullException>(() => scanner.Process(null));
        }

        #endregion

        #region Movements and order

        [TestMethod]
        public void Process_ShouldCountOneMovement_WhenChangesFollowFast()
        {
            // Arrange
            var trace = Noise("BARO_KNOB", 10, 4, 6);

            // Act
            var candidates = Scan(trace);

            // Assert
            Assert.AreEqual(1, candidates.Single().Movements);
        }

        [TestMethod]
        public void Process_ShouldCountEachMovement_WhenUserPauses()
        {
            // Arrange
            var trace = Change("BATTERY", 4, 1.0).Concat(Change("BATTERY", 6, 0.0)).Concat(Change("BATTERY", 8, 1.0));

            // Act
            var candidate = Scan(trace).Single();

            // Assert
            Assert.AreEqual(3, candidate.Movements);
            Assert.AreEqual(1.0, candidate.LastValue);
        }

        [TestMethod]
        public void Process_ShouldCountEachPress_WhenPushButtonAlwaysSendsSameValue()
        {
            // Arrange
            var trace = Change("AS530_CDI", 4, 0.0).Concat(Change("AS530_CDI", 6, 0.0));

            // Act
            var candidate = Scan(trace).Single();

            // Assert
            Assert.AreEqual(2, candidate.Movements);
        }

        [TestMethod]
        public void GetCandidates_ShouldPutRepeatedMovementFirst()
        {
            // Arrange
            var trace = Change("UNRELATED", ListeningStart, 1.0)
                .Concat(Change("BATTERY", 4, 1.0))
                .Concat(Change("BATTERY", 6, 0.0));

            // Act
            var names = Scan(trace).Select(candidate => candidate.Name).ToArray();

            // Assert
            CollectionAssert.AreEqual(new[] { "BATTERY", "UNRELATED" }, names);
        }

        [TestMethod]
        public void GetCandidates_ShouldPutCauseBeforeSideEffect()
        {
            // Arrange
            var trace = Change("BATTERY", 4, 1.0).Concat(Noise("ANNUNCIATOR", 10, 4.1, 5));

            // Act
            var names = Scan(trace).Select(candidate => candidate.Name).ToArray();

            // Assert
            CollectionAssert.AreEqual(new[] { "BATTERY", "ANNUNCIATOR" }, names);
        }

        [TestMethod]
        public void GetCandidates_ShouldPutQuietVariableFirst()
        {
            // Arrange
            var trace = Noise("NOISY_KNOB", 1, 0, 4).Concat(Noise("NOISY_KNOB", 20, 4, 5)).Concat(Change("SWITCH", 6, 1.0));

            // Act
            var names = Scan(trace).Select(candidate => candidate.Name).ToArray();

            // Assert
            CollectionAssert.AreEqual(new[] { "SWITCH", "NOISY_KNOB" }, names);
        }

        #endregion

        private static IReadOnlyList<AircraftScanCandidate> Scan(IEnumerable<AircraftChange> trace)
        {
            var scanner = new AircraftScanner(TimeSpan.Zero);
            foreach (var change in trace.OrderBy(change => change.Time)) scanner.Process(change);
            return scanner.GetCandidates();
        }

        private static AircraftChange[] Change(string name, double seconds, object value) =>
            [new AircraftChange(name, value, TimeSpan.FromSeconds(seconds))];

        private static IEnumerable<AircraftChange> Noise(string name, int changesPerSecond, double from, double to)
        {
            var count = (int)((to - from) * changesPerSecond);
            return Enumerable.Range(0, count)
                .SelectMany(i => Change(name, from + (double)i / changesPerSecond, (double)i));
        }
    }
}
