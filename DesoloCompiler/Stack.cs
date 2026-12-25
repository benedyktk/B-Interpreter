namespace DesoloCompiler;

public class Stack<T>
{
    readonly public List<T> Main = new();
    public void Push(T ToPush)
    {
        Main.Add(ToPush);
    }
    public T ReadTop()
    {
        if (Main.Count == 0)
        {
            return default;
        }
        return Main[^1];
    }
    public T Pop()
    {
        T ToReturn = ReadTop();
        Main.RemoveAt(Main.Count - 1);
        return ToReturn;
    }
    public int Size => Main.Count;
}
//public class List<T>
//{
//    private T[] arr = new T[4];
//    public int Count = 0;
//    public void Add(T ToAdd)
//    {
//        if (Count == arr.Length) DoubleCapacity();
//        arr[Count] = ToAdd;
//        Count++;
//    }
//    private void DoubleCapacity()
//    {
//        T[] newbie = new T[arr.Length * 2];
//        for (int i = 0; i < arr.Length; i++)
//        {
//            newbie[i] = arr[i];
//        }
//        arr = newbie;
//    }
//    public void RemoveAt(System.Index index)
//    {
//        int i = index.GetOffset(Count);
//        if (i >= Count || i < 0) throw new IndexOutOfRangeException("Tried to remove element outside of list.");
//        for (int j = i + 1; j < Count; j++)
//        {
//            arr[j - 1] = arr[j];
//        }
//        Count--; arr[Count] = default;
//    }
//    public T this[System.Index index]
//    {
//        get
//        {
//            int i = index.GetOffset(Count);
//            if (i >= Count || i < 0) throw new IndexOutOfRangeException("Tried to access element outside of list.");
//            return arr[i];
//        }
//        set
//        {
//            int i = index.GetOffset(Count);
//            if (i >= Count || i < 0) throw new IndexOutOfRangeException("Tried to access element outside of list.");
//            arr[i] = value;
//        }
//    }
//    public T[] ToArray()
//    {
//        T[] result = new T[Count];
//        for (int i = 0; i < Count; i++)
//        {
//            result[i] = arr[i];
//        }
//        return result;
//    }
//}