using System;
using System.Collections.Generic;

namespace BlindProtocol.Core
{
    public enum DoorControlResult
    {
        Success,
        Cooldown,
        TemporaryFailure,
        Occupied
    }

    public readonly struct CameraAvailability
    {
        public bool Operational { get; }
        public float RemainingSeconds { get; }

        public CameraAvailability(bool operational, float remainingSeconds)
        {
            Operational = operational;
            RemainingSeconds = remainingSeconds;
        }
    }

    public sealed class EscapeState
    {
        private const double CameraCycleSeconds = 10d;
        private const double CameraOutageSeconds = 4d;
        private const double DoorCooldownSeconds = 2d;
        private const double DoorFailureSeconds = 3d;
        // BP-04: the escape window that ends in mission failure.
        public const double CountdownSeconds = 120d;

        private readonly Dictionary<string, double> doorReadyAt = new(StringComparer.Ordinal);
        private readonly Dictionary<string, double> doorFailureEndsAt = new(StringComparer.Ordinal);
        private int acceptedDoorCommands;
        private double startedAt;

        public bool Active { get; private set; }
        public bool Complete { get; private set; }
        // BP-04 / BP-05: once the countdown expires the mission is lost and cannot be completed.
        public bool Failed { get; private set; }
        public string FailureReason { get; private set; } = string.Empty;
        public double StartedAt => startedAt;
        public void Reset()
        {
            Active = false; Complete = false; Failed = false; FailureReason = string.Empty;
            startedAt = 0; acceptedDoorCommands = 0;
            doorReadyAt.Clear(); doorFailureEndsAt.Clear();
        }

        public void Begin(double now)
        {
            if (Active || Complete || Failed) return;
            Active = true;
            startedAt = now;
        }

        // 0 when the countdown is not running, so the HUD never shows a stale time.
        public float RemainingSeconds(double now)
        {
            if (!Active || Complete || Failed) return 0f;
            return (float)Math.Max(0d, CountdownSeconds - Math.Max(0d, now - startedAt));
        }

        // Starts once and only once; the caller owns the failure transition.
        public bool Expire(double now)
        {
            if (!Active || Complete || Failed) return false;
            if (Math.Max(0d, now - startedAt) < CountdownSeconds) return false;
            Failed = true;
            FailureReason = "Red alert countdown expired before extraction.";
            return true;
        }

        public CameraAvailability GetCameraAvailability(int cameraIndex, int cameraCount, double now)
        {
            if (!Active || Complete || cameraCount <= 0) return new CameraAvailability(true, 0f);
            double elapsed = Math.Max(0d, now - startedAt);
            int cycle = (int)(elapsed / CameraCycleSeconds);
            double phase = elapsed % CameraCycleSeconds;
            bool offline = phase < CameraOutageSeconds && cameraIndex == cycle % cameraCount;
            return new CameraAvailability(!offline, offline ? (float)(CameraOutageSeconds - phase) : 0f);
        }

        public DoorControlResult TryControlDoor(string doorId, double now)
        {
            if (string.IsNullOrWhiteSpace(doorId)) throw new ArgumentException("Door ID is required.", nameof(doorId));
            if (!Active || Complete) return DoorControlResult.Success;
            if (doorFailureEndsAt.TryGetValue(doorId, out double failureEnd) && now < failureEnd) return DoorControlResult.TemporaryFailure;
            if (doorReadyAt.TryGetValue(doorId, out double readyAt) && now < readyAt) return DoorControlResult.Cooldown;

            acceptedDoorCommands++;
            doorReadyAt[doorId] = now + DoorCooldownSeconds;
            if (acceptedDoorCommands % 3 != 0) return DoorControlResult.Success;
            doorFailureEndsAt[doorId] = now + DoorFailureSeconds;
            return DoorControlResult.TemporaryFailure;
        }

        public float GetDoorWait(string doorId, double now)
        {
            double failure = doorFailureEndsAt.TryGetValue(doorId, out double failureEnd) ? failureEnd : 0d;
            double cooldown = doorReadyAt.TryGetValue(doorId, out double readyAt) ? readyAt : 0d;
            return (float)Math.Max(0d, Math.Max(failure, cooldown) - now);
        }

        public bool TryComplete(bool objectivesComplete)
        {
            if (!Active || Complete || Failed || !objectivesComplete) return false;
            Complete = true;
            return true;
        }
    }
}
