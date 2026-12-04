public class PhoneTask
{
    public int Number;
    public int TargetMeters;
    public int Meters;
    public float StartMeters;

    public float Money;

    public bool IsComplete => Meters == TargetMeters;
}