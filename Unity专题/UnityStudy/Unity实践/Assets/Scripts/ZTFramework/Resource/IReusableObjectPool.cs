namespace ZTFramework.Resource
{
    internal interface IReusableObjectPool
    {
        bool Collect(ReusableObject reusableObject, bool immediate);
    }
}