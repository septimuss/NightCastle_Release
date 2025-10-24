using WorldTime;
using System;

[Serializable]
public class CurrentTime
{
    public ETimeZone timeZone;
    public int days;
    public int hours;
    public int mins;
    public TimeSpan timeSpan;
    public int cumulateMins;
}
