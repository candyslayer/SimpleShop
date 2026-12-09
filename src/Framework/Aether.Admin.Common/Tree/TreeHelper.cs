namespace Aether.Common.Tree;

public static class TreeHelper
{
    public static List<T> BuildTree<T>(
        IEnumerable<T> items,
        Func<T, Guid> idSelector,
        Func<T, Guid?> parentIdSelector,
        Action<T, T> addChildAction)
    {
        var list = items.ToList();
        var map = list.ToDictionary(idSelector);
        foreach (var node in list)
        {
            var parentId = parentIdSelector(node);
            if (parentId is { } pId && map.TryGetValue(pId, out var parent))
            {
                addChildAction(parent, node);
            }
        }
        return list.Where(x => parentIdSelector(x) is null || !map.ContainsKey(parentIdSelector(x)!.Value)).ToList();
    }
}
