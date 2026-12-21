
public interface IGameService
{
}

public interface IInitializeGameService : IGameService
{
     public void Init();
}

public interface IShutdownGameService : IGameService
{
     public void Shutdown();
}