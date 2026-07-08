public static class TargetingStrategyFactory
{
    public static ITargetingStrategy Create(TowerTargetingMode mode)
    {
        switch (mode)
        {
            case TowerTargetingMode.Closest:
                return new ClosestTargeting();
            case TowerTargetingMode.LowestHealth:
                return new LowestHealthTargeting();
            case TowerTargetingMode.FirstInRange:
            default:
                return new FirstInRangeTargeting();
        }
    }
}
