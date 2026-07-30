namespace ZTFramework.UI
{
    public interface IUIBindingData
    {
    }

    public sealed class UIBindingData<T> : IUIBindingData
    {
        public T Data { get; }

        public UIBindingData(T data)
        {
            Data = data;
        }
    }

    public sealed class UIBindingData<T1, T2> : IUIBindingData
    {
        public T1 Data1 { get; }
        public T2 Data2 { get; }

        public UIBindingData(T1 data1, T2 data2)
        {
            Data1 = data1;
            Data2 = data2;
        }
    }
}