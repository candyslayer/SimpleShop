using Aether.Common.Tree;

namespace Aether.UnitTests;

public class TreeTests
{
    private sealed record TreeNode(Guid Id, Guid? ParentId, string Name, List<TreeNode> Children);

    [Fact]
    public void BuildTree_CorrectlyAssemblesParentAndChildren()
    {
        var rootId = Guid.NewGuid();
        var child1Id = Guid.NewGuid();
        var child2Id = Guid.NewGuid();
        var grandChildId = Guid.NewGuid();

        var nodes = new List<TreeNode>
        {
            new(rootId, null, "Root", []),
            new(child1Id, rootId, "Child 1", []),
            new(child2Id, rootId, "Child 2", []),
            new(grandChildId, child1Id, "GrandChild", [])
        };

        var tree = TreeHelper.BuildTree(
            nodes,
            x => x.Id,
            x => x.ParentId,
            (parent, child) => parent.Children.Add(child));

        Assert.Single(tree);
        var root = tree[0];
        Assert.Equal("Root", root.Name);
        Assert.Equal(2, root.Children.Count);

        var c1 = root.Children.First(c => c.Id == child1Id);
        Assert.Single(c1.Children);
        Assert.Equal("GrandChild", c1.Children[0].Name);
    }

    [Fact]
    public void BuildTree_MultipleRootsAndOrphans_HandledGracefully()
    {
        var root1 = Guid.NewGuid();
        var root2 = Guid.NewGuid();
        var orphan = Guid.NewGuid();
        var unknownParent = Guid.NewGuid();

        var nodes = new List<TreeNode>
        {
            new(root1, null, "Root 1", []),
            new(root2, null, "Root 2", []),
            new(orphan, unknownParent, "Orphan", [])
        };

        var tree = TreeHelper.BuildTree(
            nodes,
            x => x.Id,
            x => x.ParentId,
            (parent, child) => parent.Children.Add(child));

        Assert.Equal(3, tree.Count);
    }
}
