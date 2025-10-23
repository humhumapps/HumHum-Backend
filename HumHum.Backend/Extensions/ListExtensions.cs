using System;
using System.Collections.Generic;

namespace HumHum.Backend.Extensions
{
    public static class ListExtensions
    {
        public static List<List<T>> SplitList<T>(this List<T> dataList, int size)
        {
            var list = new List<List<T>>();

            for (int i = 0; i < dataList.Count; i += size)
            {
                list.Add(item: dataList.GetRange(index: i, count: Math.Min(val1: size, val2: dataList.Count - i)));
            }

            return list;
        }

        public static List<T> ChangeEach<T>(this List<T> dataList, Func<int, T, T> predicate)
        {
            for (int i = 0; i < dataList.Count; i++)
            {
                dataList[i] = predicate(i, dataList[i]);
            }

            return dataList;
        }

        public static (int index, T element)? FirstOrDefaultWithIndex<T>(this List<T> source, Func<T, bool> predicate)
        {
            if (source == null)
            {
                throw new ArgumentNullException("Source list can't be null");
            }

            if (predicate == null)
            {
                throw new ArgumentNullException("Predicate list can't be null");
            }

            for (int i = 0; i < source.Count; i++)
            {
                if (predicate(source[i]))
                {
                    return (i, source[i]);
                }
            }

            return null;
        }
    }
}
