using System;
using System.Collections.Generic;

namespace ZTFramework.UI
{
    public interface IUIModelDataChangeObserver
    {
        uint GetInterestedPropID();
        void OnDataChanged(uint propID, params object[] args);
    }

    public abstract class UIBaseModel
    {
        private readonly List<IUIModelDataChangeObserver> _observers = new List<IUIModelDataChangeObserver>();

        public void AddObserver(IUIModelDataChangeObserver observer)
        {
            if (observer != null && !_observers.Contains(observer))
            {
                _observers.Add(observer);
            }
        }

        public void RemoveObserver(IUIModelDataChangeObserver observer)
        {
            if (observer != null)
            {
                _observers.Remove(observer);
            }
        }

        protected void NotifyDataChanged(uint propID, params object[] args)
        {
            var snapshot = new List<IUIModelDataChangeObserver>(_observers);
            foreach (var observer in snapshot)
            {
                if (observer == null)
                {
                    continue;
                }

                var interested = observer.GetInterestedPropID();
                if ((interested & propID) == 0 && interested != uint.MaxValue)
                {
                    continue;
                }

                try
                {
                    observer.OnDataChanged(propID, args);
                }
                catch (Exception e)
                {
                    UnityEngine.Debug.LogError($"[UIBaseModel] Observer callback failed: {e}");
                }
            }
        }
    }
}