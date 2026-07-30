namespace ZTFramework.Resource
{
    public interface IResLoader
    {
        T GetRes<T>(string resPath) where T : class;
        T GetResInstance<T>(string resPath) where T : class;
    }
}