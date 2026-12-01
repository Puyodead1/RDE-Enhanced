namespace System.Collections.Generic;

public class WeightedList<T> : IList<T>, ICollection<T>, IEnumerable<T>, IEnumerable, IReadOnlyList<T>, IReadOnlyCollection<T>
{
	public struct Enumerator : IEnumerator<T>, IDisposable, IEnumerator
	{
		private readonly WeightedList<T> _list;

		private readonly int _version;

		private int _index;

		private int _indexWgt;

		private T _current;

		private int _currentWgt;

		public T Current => _current;

		object IEnumerator.Current => Current;

		internal Enumerator(WeightedList<T> list)
		{
			_index = 0;
			_indexWgt = 0;
			_current = default(T);
			_currentWgt = 0;
			_list = list;
			_version = list._version;
		}

		private bool MoveNextList()
		{
			if (_index < _list._items.Count)
			{
				_current = _list._items[_index];
				_currentWgt = _list._weights[_index];
				_index++;
				return true;
			}
			_current = default(T);
			_currentWgt = 0;
			_index = _list.Count + 1;
			return false;
		}

		public bool MoveNext()
		{
			if (_version != _list._version)
			{
				throw new InvalidOperationException("Collection was modified enumeration operation may not execute.");
			}
			if (_indexWgt >= _currentWgt - 1)
			{
				_indexWgt = 0;
				return MoveNextList();
			}
			_indexWgt++;
			return true;
		}

		public void Reset()
		{
			if (_version != _list._version)
			{
				throw new InvalidOperationException("Collection was modified enumeration operation may not execute.");
			}
			_index = 0;
			_indexWgt = 0;
			_current = _list._items[_index];
			_currentWgt = _list._weights[_index];
		}

		public void Dispose()
		{
		}
	}

	private readonly List<T> _items;

	private readonly List<int> _weights;

	private int _size;

	private int _version;

	public bool IsReadOnly => false;

	public List<T> Items => _items;

	public int Count => _size;

	public T this[int index]
	{
		get
		{
			if (index >= Count)
			{
				throw new ArgumentOutOfRangeException("value");
			}
			int localIdx = GlobalToLocalIndex(index);
			if (localIdx < 0)
			{
				return default(T);
			}
			return _items[localIdx];
		}
		set
		{
			if (index >= Count)
			{
				throw new ArgumentOutOfRangeException("value");
			}
			int localIdx = GlobalToLocalIndex(index);
			if (localIdx >= 0)
			{
				_size -= _weights[localIdx] + 1;
				_items[localIdx] = value;
				_weights[localIdx] = 1;
				_version++;
			}
		}
	}

	public int this[T item]
	{
		get
		{
			int index = _items.IndexOf(item);
			if (index < 0)
			{
				return 0;
			}
			return _weights[index];
		}
		set
		{
			int index = _items.IndexOf(item);
			if (index < 0)
			{
				Add(item, value);
				return;
			}
			if (_weights[index] + value <= 0)
			{
				RemoveAt_Internal(index);
				return;
			}
			_size -= _weights[index] + value;
			_weights[index] = value;
			_version++;
		}
	}

	public WeightedList()
	{
		_size = 0;
		_items = new List<T>();
		_weights = new List<int>();
	}

	public WeightedList(int capacity)
	{
		_size = 0;
		_items = new List<T>(capacity);
		_weights = new List<int>(capacity);
	}

	public WeightedList(IEnumerable<T> enumerable)
		: this()
	{
		foreach (T item in enumerable)
		{
			Add(item);
		}
	}

	private int GlobalToLocalIndex(int index)
	{
		if (_items.Count == Count)
		{
			return index;
		}
		for (int i = 0; i < _items.Count; i++)
		{
			index -= _weights[i];
			if (index < 0)
			{
				return i;
			}
		}
		return -1;
	}

	public int IndexOf(T item)
	{
		if (_items.Count == Count)
		{
			return _items.IndexOf(item);
		}
		int index = 0;
		for (int i = 0; i < _items.Count; i++)
		{
			if (_items[i].Equals(item))
			{
				return index;
			}
			index += _weights[i];
		}
		return -1;
	}

	public void Add(T item, int weight)
	{
		if (weight >= 1)
		{
			int itemIdx = _items.IndexOf(item);
			if (itemIdx < 0)
			{
				_items.Add(item);
				_weights.Add(weight);
			}
			else
			{
				_weights[itemIdx] += weight;
			}
			_size += weight;
			_version++;
		}
	}

	public void Add(T item)
	{
		Add(item, 1);
	}

	public void Insert(int index, T item)
	{
		if (index > Count)
		{
			throw new ArgumentOutOfRangeException("index");
		}
		int localIdx = GlobalToLocalIndex(index);
		if (localIdx < 0)
		{
			localIdx = _items.Count;
			_items.Insert(localIdx, item);
			_weights.Insert(localIdx, 1);
			_size++;
			_version++;
		}
		else
		{
			_weights[localIdx]++;
			_size++;
			_version++;
		}
	}

	public bool Contains(T item)
	{
		return _items.Contains(item);
	}

	public bool Remove(T item, int weight)
	{
		if (weight < 1)
		{
			return false;
		}
		int itemIdx = _items.IndexOf(item);
		if (itemIdx >= 0)
		{
			int remove = Math.Min(weight, _weights[itemIdx]);
			if (_weights[itemIdx] - remove > 0)
			{
				_size -= remove;
				_weights[itemIdx] -= remove;
				_version++;
				return true;
			}
			RemoveAt_Internal(itemIdx);
			return true;
		}
		return false;
	}

	public bool Remove(T item)
	{
		int itemIdx = _items.IndexOf(item);
		if (itemIdx >= 0)
		{
			RemoveAt_Internal(itemIdx);
			return true;
		}
		return false;
	}

	public void RemoveAt(int index)
	{
		if (index >= Count)
		{
			throw new ArgumentOutOfRangeException("index");
		}
		int localIdx = GlobalToLocalIndex(index);
		if (localIdx >= 0)
		{
			RemoveAt_Internal(localIdx);
		}
	}

	private void RemoveAt_Internal(int index)
	{
		_size -= _weights[index];
		_items.RemoveAt(index);
		_weights.RemoveAt(index);
		_version++;
	}

	public void Clear()
	{
		_items.Clear();
		_weights.Clear();
		_size = 0;
		_version++;
	}

	public void TrimExcess()
	{
		_items.TrimExcess();
		_weights.TrimExcess();
	}

	public void CopyTo(T[] array, int arrayIndex)
	{
		int index = arrayIndex;
		using IEnumerator<T> enumerator = GetEnumerator();
		while (enumerator.MoveNext())
		{
			T item = enumerator.Current;
			array[index] = item;
			index++;
		}
	}

	public IEnumerator<T> GetEnumerator()
	{
		return new Enumerator(this);
	}

	IEnumerator IEnumerable.GetEnumerator()
	{
		return new Enumerator(this);
	}
}
