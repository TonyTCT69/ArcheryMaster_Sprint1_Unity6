public static class ExperienceGainPolicy
{
    public const int Divisor = 4;

    public static int Adjust(int rawExperience)
    {
        return rawExperience > 0
            ? rawExperience / Divisor
            : 0;
    }
}
