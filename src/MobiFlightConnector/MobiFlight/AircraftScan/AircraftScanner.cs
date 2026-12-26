using System;
using System.Collections.Generic;
using System.Linq;

namespace MobiFlight.AircraftScan
{
    /// <summary>
    /// Finds the variables that change because the user moves a control, and ignores those that
    /// change all the time. It works like a radio squelch: it measures the noise first, then only
    /// lets through what is clearly louder.
    /// </summary>
    /// <remarks>
    /// The caller supplies all times, so a recorded trace gives the same result as a live scan.
    /// Not thread-safe: use one thread.
    /// </remarks>
    public class AircraftScanner
    {
        private readonly TimeSpan start;
        private readonly AircraftScanOptions options;
        private readonly Dictionary<string, Track> tracks = [];

        public AircraftScanner(TimeSpan start, AircraftScanOptions options = null)
        {
            this.start = start;
            this.options = options ?? new AircraftScanOptions();
        }

        /// <summary>
        /// The candidates, best first: quiet variables, then most movements, then the earliest.
        /// </summary>
        public IReadOnlyList<AircraftScanCandidate> GetCandidates() =>
        [
            .. tracks
                .Where(entry => entry.Value.Movements > 0)
                .Select(entry => entry.Value.ToCandidate(entry.Key))
                .OrderByDescending(candidate => candidate.IsQuiet)
                .ThenByDescending(candidate => candidate.Movements)
                .ThenBy(candidate => candidate.FirstSeen)
        ];

        public AircraftScanPhase GetPhase(TimeSpan now)
        {
            var elapsed = now - start;

            if (elapsed < options.Settle) return AircraftScanPhase.Settling;
            if (elapsed < options.Settle + options.HandsOff) return AircraftScanPhase.HandsOff;
            return AircraftScanPhase.Listening;
        }

        public void Process(AircraftChange change)
        {
            ArgumentNullException.ThrowIfNull(change);

            var phase = GetPhase(change.Time);
            if (phase == AircraftScanPhase.Settling) return;

            if (!tracks.TryGetValue(change.Name, out var track))
            {
                track = new Track();
                tracks.Add(change.Name, track);
            }

            track.AddActivity(change.Time, options.Decay);

            if (phase == AircraftScanPhase.HandsOff)
            {
                track.RaiseNoiseFloor();
                return;
            }

            track.Detect(change, options);
        }

        private class Track
        {
            private double activity;
            private double noiseFloor;
            private TimeSpan? lastChange;
            private TimeSpan? lastDetection;
            private TimeSpan firstSeen;
            private object lastValue;

            public int Movements { get; private set; }

            // Each change adds 1 and the sum fades with time, so steady noise settles at a level.
            public void AddActivity(TimeSpan time, TimeSpan decay)
            {
                var pause = time - (lastChange ?? time);
                var fade = pause > TimeSpan.Zero ? Math.Exp(-pause / decay) : 1;

                activity = activity * fade + 1;
                lastChange = time;
            }

            public void RaiseNoiseFloor() => noiseFloor = Math.Max(noiseFloor, activity);

            public void Detect(AircraftChange change, AircraftScanOptions options)
            {
                // A quiet variable has a floor of 0, so its first change passes
                var isNoise = activity <= noiseFloor * options.GateFactor;
                if (isNoise) return;

                var isNewMovement = lastDetection is null || change.Time - lastDetection > options.Decay;
                if (isNewMovement) Movements++;
                if (lastDetection is null) firstSeen = change.Time;

                lastDetection = change.Time;
                lastValue = change.Value;
            }

            public AircraftScanCandidate ToCandidate(string name) =>
                new(name, lastValue, noiseFloor == 0, Movements, firstSeen);
        }
    }
}
