public static class ListExtension
{
    //>>>> READ
    public static bool TryGetValue<T>(this List<T> list, int id, out T value)
    {
        if (id >= 0 && list.Count > id)
        {
            value = list[id];
            return true;
        }

        value = default!;
        return false;
    }
    public static bool TryGetLast<T>(this List<T> list, out T value)
    {
        if (list.Count > 0)
        {
            value = list[^1];
            return true;
        }

        value = default!;
        return false;
    }

    //>>>> REMOVE
    public static T RemoveLast<T>(this List<T> list)
    {
        var save = list[^1];
        list.RemoveAt(list.Count - 1);

        return save;
    }
    public static void RemoveAfter<T>(this List<T> list, int id)
    {
        var srt = id + 1;
        if (list.Count <= srt)
            return;

        list.RemoveRange(srt, list.Count - srt);
    }
}