using System;

public static class PlayTimeFormatter
{
    public static string Format(double totalSeconds)
    {
        if (double.IsNaN(totalSeconds) ||
            double.IsInfinity(totalSeconds) ||
            totalSeconds < 60d)
        {
            return "< 1 min";
        }

        long totalMinutes = (long)Math.Floor(totalSeconds / 60d);
        if (totalMinutes < 60L)
            return totalMinutes + " min";

        long hours = totalMinutes / 60L;
        long minutes = totalMinutes % 60L;
        return hours + " h " + minutes.ToString("00") + " min";
    }
}
