using System;

namespace BlindProtocol.Multiplayer
{
    public static class PoseCorrectionProtocol
    {
        public static uint Next(uint revision) => unchecked(revision + 1);
        public static bool NeedsApply(uint incoming, uint applied) => unchecked((int)(incoming - applied)) > 0;
    }

    // Turns a service failure into one actionable sentence for the player.
    public static class ConnectionErrorText
    {
        public static string Describe(string code, string message, bool offline)
        {
            // Our own input validation already reads as an instruction.
            if (code == nameof(ArgumentException)) return message;
            if (offline) return "No internet connection. Reconnect to the internet, then try again.";
            string detail = (message ?? string.Empty).ToLowerInvariant();
            if (detail.Contains("is full") || detail.Contains("lobbyfull"))
                return "That room is full (4 players). Wait for a free slot or create your own room.";
            if (detail.Contains("is locked")) return "That match has already started. Ask the host to return to the lobby.";
            if (detail.Contains("not found")) code = "SessionNotFound";
            switch (code)
            {
                case "SessionNotFound":
                case "SessionDeleted":
                case "AllocationNotFound":
                case "InvalidSessionIdentifier":
                case "InvalidParameter":
                    return "No open room has that code. Check it, or ask the host for a new one (a code expires when the host leaves).";
                case "NotAuthorized":
                case "Forbidden":
                case "AuthenticationException":
                    return "Online sign-in was rejected. Check your connection and system clock, then try again.";
                case "RateLimitExceeded":
                    return "Too many attempts. Wait a few seconds, then try again.";
                case nameof(TimeoutException):
                case "MatchmakerAssignmentTimeout":
                    return "The online service took too long to answer. Check your connection, then try again.";
                case "NetworkSetupFailed":
                case "NetworkManagerStartFailed":
                case "TransportInvalid":
                    return "The network link could not be opened. Check the firewall, then try again.";
                default:
                    return "Could not connect. Check your internet connection and try again. (" + code + ")";
            }
        }
    }

    // Network jitter delivers poses in bunches, so distance is budgeted over time, not per message.
    public sealed class MovementBudget
    {
        private const double Burst = 4, Tolerance = .25;
        private double metres = Burst;
        private double previous = double.NaN;
        public bool TryMove(double distance, double now, double maximumSpeed)
        {
            if (!double.IsNaN(previous)) metres = Math.Min(Burst, metres + Math.Max(0, now - previous) * maximumSpeed);
            previous = now;
            if (distance > metres + Tolerance) return false;
            metres = Math.Max(0, metres - distance);
            return true;
        }
    }

    public sealed class CommandRateLimiter
    {
        private const double Capacity = 40, RefillPerSecond = 30;
        private double tokens = Capacity;
        private double previous = double.NaN;
        public bool TryConsume(double now)
        {
            if (double.IsNaN(now) || double.IsInfinity(now)) return false;
            if (!double.IsNaN(previous)) tokens = Math.Min(Capacity, tokens + Math.Max(0, now - previous) * RefillPerSecond);
            previous = double.IsNaN(previous) ? now : Math.Max(previous, now);
            if (tokens < 1) return false;
            tokens--;
            return true;
        }
    }
}
