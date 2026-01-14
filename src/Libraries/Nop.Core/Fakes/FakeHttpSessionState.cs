using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using System.Web;
using System.Web.SessionState;

namespace Nop.Core.Fakes
{
    public class FakeHttpSessionState : HttpSessionStateBase, IEnumerable
    {
        private readonly Dictionary<string, object> _sessionItems;

        public FakeHttpSessionState(Dictionary<string, object> sessionItems)
        {
            _sessionItems = sessionItems ?? new Dictionary<string, object>();
        }

        public override int Count
        {
            get { return _sessionItems.Count; }
        }

        public override NameObjectCollectionBase.KeysCollection Keys
        {
            get
            {
                var collection = new NameValueCollection();
                foreach (var key in _sessionItems.Keys)
                {
                    collection.Add(key, null);
                }
                return collection.Keys;
            }
        }

        public override object this[string name]
        {
            get { return _sessionItems.ContainsKey(name) ? _sessionItems[name] : null; }
            set { _sessionItems[name] = value; }
        }

        public bool Exists(string key)
        {
            return _sessionItems.ContainsKey(key) && _sessionItems[key] != null;
        }

        public object this[int index]
        {
            get { return index >= 0 && index < _sessionItems.Count ? _sessionItems.ElementAt(index).Value : null; }
            set
            {
                if (index >= 0 && index < _sessionItems.Count)
                {
                    var key = _sessionItems.Keys.ElementAt(index);
                    _sessionItems[key] = value;
                }
            }
        }

        public override void Add(string name, object value)
        {
            _sessionItems[name] = value;
        }

        public IEnumerator GetEnumerator()
        {
            return _sessionItems.GetEnumerator();
        }

        public override void Remove(string name)
        {
            _sessionItems.Remove(name);
        }
    }
}
