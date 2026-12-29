namespace Liero.Core.Tests;

public class MapBuilderTests
{
    private static readonly (int X, int Y) Middle = (200, 125);

    [Fact]
    public void A_fast_stroke_leaves_no_gaps_and_is_undone_in_one_step()
    {
        var builder = CreateBuilder(Cell.Dirt);
        var before = builder.Terrain.Copy();

        builder.StartStroke();
        builder.Paint((50, 60), (300, 180), radius: 4, Cell.Air);
        builder.Paint((300, 180), (350, 180), radius: 4, Cell.Air);
        builder.EndStroke();

        for (var x = 50; x <= 300; x++)
        {
            Assert.Equal(Cell.Air, builder.Terrain[x, 60 + (x - 50) * 120 / 250]);
        }

        var after = builder.Terrain.Copy();
        builder.Undo();
        Assert.True(builder.Terrain.LooksLike(before));
        Assert.False(builder.CanUndo);

        builder.Redo();
        Assert.True(builder.Terrain.LooksLike(after));
        Assert.False(builder.CanRedo);
    }

    [Fact]
    public void The_smallest_brush_paints_one_cell()
    {
        var builder = CreateBuilder(Cell.Dirt);

        Stroke(builder, Middle, Cell.Rock, radius: 0);

        Assert.Equal(Cell.Rock, builder.Terrain[Middle.X, Middle.Y]);
        Assert.Equal(Cell.Dirt, builder.Terrain[Middle.X + 1, Middle.Y]);
    }

    [Fact]
    public void The_frame_of_rock_cannot_be_painted_away()
    {
        var builder = CreateBuilder(Cell.Dirt);

        Stroke(builder, (0, 0), Cell.Air, radius: 30);
        Stroke(builder, (-500, 9000), Cell.Air, radius: 30);

        Assert.Equal(Cell.Rock, builder.Terrain[0, 0]);
        Assert.Equal(Cell.Rock, builder.Terrain[2, 10]);
        Assert.Equal(Cell.Air, builder.Terrain[3, 10]);
    }

    [Fact]
    public void A_stroke_that_changes_nothing_is_not_a_step_and_keeps_what_can_be_redone()
    {
        var builder = CreateBuilder(Cell.Dirt);
        Stroke(builder, Middle, Cell.Air);
        builder.Undo();

        Stroke(builder, Middle, Cell.Dirt);

        Assert.False(builder.CanUndo);
        Assert.True(builder.CanRedo);
    }

    [Fact]
    public void A_new_stroke_after_undoing_ends_what_can_be_redone()
    {
        var builder = CreateBuilder(Cell.Dirt);
        Stroke(builder, Middle, Cell.Air);
        builder.Undo();

        Stroke(builder, Middle, Cell.Rock);

        Assert.False(builder.CanRedo);
    }

    [Fact]
    public void Only_the_last_steps_can_be_undone()
    {
        var builder = CreateBuilder(Cell.Dirt);
        for (var i = 0; i < MapBuilder.MostUndoSteps + 5; i++)
        {
            Stroke(builder, (20 + i * 3, 50), Cell.Air, radius: 1);
        }

        var steps = 0;
        while (builder.CanUndo)
        {
            builder.Undo();
            steps++;
        }

        Assert.Equal(MapBuilder.MostUndoSteps, steps);
    }

    [Fact]
    public void A_bigger_map_keeps_the_drawing_in_the_middle_without_the_old_frame()
    {
        var builder = CreateBuilder(Cell.Dirt);
        Stroke(builder, Middle, Cell.Rock, radius: 5);

        builder.Resize(MapSize.Large);

        var terrain = builder.Terrain;
        Assert.Equal((MapSize.Large.Width, MapSize.Large.Height), (terrain.Width, terrain.Height));
        Assert.Equal(Cell.Rock, terrain[400, 250]);
        Assert.Equal(Cell.Dirt, terrain[200, 125]);
        Assert.Equal(Cell.Rock, terrain[0, 0]);

        builder.Undo();
        Assert.Equal(MapSize.Small.Width, builder.Terrain.Width);
    }

    [Fact]
    public void It_knows_whether_there_is_something_to_save()
    {
        var builder = CreateBuilder(Cell.Dirt);
        Assert.False(builder.HasUnsavedChanges);

        Stroke(builder, Middle, Cell.Air);
        Assert.True(builder.HasUnsavedChanges);

        builder.MarkSaved();
        Assert.False(builder.HasUnsavedChanges);

        builder.Undo();
        Assert.True(builder.HasUnsavedChanges);
    }

    [Fact]
    public void The_builder_never_changes_the_map_it_was_given()
    {
        var given = new Terrain(MapSize.Small.Width, MapSize.Small.Height, Cell.Dirt);
        var builder = new MapBuilder(given);

        Stroke(builder, Middle, Cell.Air);

        Assert.Equal(Cell.Dirt, given[Middle.X, Middle.Y]);
        Assert.Equal(Cell.Dirt, given[0, 0]);
    }

    private static MapBuilder CreateBuilder(Cell fill) =>
        new(new Terrain(MapSize.Small.Width, MapSize.Small.Height, fill));

    private static void Stroke(MapBuilder builder, (int X, int Y) place, Cell cell, int radius = 8)
    {
        builder.StartStroke();
        builder.Paint(place, place, radius, cell);
        builder.EndStroke();
    }
}
