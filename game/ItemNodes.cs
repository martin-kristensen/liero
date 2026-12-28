using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Liero.Game;

/// <summary>
/// Keeps one Godot node for each item in a list from the simulation, such as rockets or crates.
/// Nodes are added and removed as the items come and go.
/// </summary>
public sealed class ItemNodes<T>(Node parent, Func<T, int> getId, Func<T, PackedScene> getScene, Action<T, Node3D> place)
{
    private readonly Dictionary<int, Node3D> _nodes = [];

    public void Show(IReadOnlyList<T> items)
    {
        foreach (var item in items)
        {
            if (_nodes.TryGetValue(getId(item), out var node))
            {
                place(item, node);
                continue;
            }

            node = getScene(item).Instantiate<Node3D>();
            _nodes.Add(getId(item), node);
            parent.AddChild(node);
            place(item, node);

            // Start here, instead of sliding in from the corner of the map.
            node.ResetPhysicsInterpolation();
        }

        var alive = items.Select(getId).ToHashSet();
        foreach (var id in _nodes.Keys.Where(id => !alive.Contains(id)).ToList())
        {
            _nodes[id].QueueFree();
            _nodes.Remove(id);
        }
    }

    /// <summary>Ids start over in a new round, so the nodes from the last one must go.</summary>
    public void Clear() => Show([]);
}
