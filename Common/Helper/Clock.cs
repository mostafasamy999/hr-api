namespace HrApi.clock;
public interface IClock
{
    DateOnly GetCurrentTime();
}

public class ClockImplementation : IClock
{
    public DateOnly GetCurrentTime()
    {
        return DateOnly.FromDateTime(DateTime.Today);
    }
}