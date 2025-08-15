using System;

namespace ImmutableMethodAnalyzer.Sample;

public class Spaceship
{
    public Spaceship(long speed)
    {
        Speed = speed;
    }
    
    public Spaceship() : this(0)
    {
    }
    
    
    public long Speed { get; }
   
    public Spaceship SetSpeed(long speed)
    {
        if (speed > 299_792_458)
            throw new ArgumentOutOfRangeException(nameof(speed));

        return this;
        
        //return new Spaceship(speed);
    }
}

public class ImmutableMethodAttribute : Attribute
{
    
}