// Familia de productos del ProjectileFactory: cada proyectil se inicializa polimórficamente.
public interface IProjectile
{
    void Launch(ProjectileLaunchContext ctx);
}
