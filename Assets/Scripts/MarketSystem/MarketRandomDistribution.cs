using System;

public interface IMarketRandomDistribution
{
    double Sample();
}

// 正規分布（Box-Muller法）
public class NormalDistribution : IMarketRandomDistribution
{
    private readonly Random _random;

    public NormalDistribution(int? seed = null)
    {
        _random = seed.HasValue ? new Random(seed.Value) : new Random();
    }

    public double Sample()
    {
        double u1 = 1.0 - _random.NextDouble();
        double u2 = 1.0 - _random.NextDouble();
        return Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Sin(2.0 * Math.PI * u2);
    }
}

// Student-t分布（自由度df。暫定推奨案）
public class StudentTDistribution : IMarketRandomDistribution
{
    private readonly NormalDistribution _normal;
    private readonly Random _random;
    private readonly double _degreesOfFreedom;

    public StudentTDistribution(double degreesOfFreedom = 4.0, int? seed = null)
    {
        _degreesOfFreedom = Math.Max(3.0, degreesOfFreedom);
        _normal = new NormalDistribution(seed);
        _random = seed.HasValue ? new Random(seed.Value + 1) : new Random();
    }

    public double Sample()
    {
        double z = _normal.Sample();
        double chi2 = 0.0;
        int k = (int)Math.Round(_degreesOfFreedom);
        for (int i = 0; i < k; i++)
        {
            double g = _normal.Sample();
            chi2 += g * g;
        }
        return z / Math.Sqrt(chi2 / k);
    }
}