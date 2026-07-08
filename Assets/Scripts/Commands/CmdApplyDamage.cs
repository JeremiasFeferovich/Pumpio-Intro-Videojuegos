public class CmdApplyDamage : ICommand
{
    readonly IDamageable target;
    readonly int amount;

    public CmdApplyDamage(IDamageable target, int amount)
    {
        this.target = target;
        this.amount = amount;
    }

    public void Execute()
    {
        if (target != null)
            target.TakeDamage(amount);
    }
}
