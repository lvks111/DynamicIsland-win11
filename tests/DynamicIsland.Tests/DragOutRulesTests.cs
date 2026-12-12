using System.Windows;
using DynamicIsland.Models;
using DynamicIsland.Services;

namespace DynamicIsland.Tests;

public class DragOutRulesTests
{
    [Theory]
    [InlineData(ShelfItemKind.File, false, DragDropEffects.Copy)]
    [InlineData(ShelfItemKind.File, true, DragDropEffects.Copy | DragDropEffects.Move)]
    [InlineData(ShelfItemKind.Text, false, DragDropEffects.Copy)]
    [InlineData(ShelfItemKind.Text, true, DragDropEffects.Copy | DragDropEffects.Move)]
    [InlineData(ShelfItemKind.Link, false, DragDropEffects.Copy | DragDropEffects.Link)]
    [InlineData(ShelfItemKind.Link, true, DragDropEffects.Copy | DragDropEffects.Link)]
    public void Can_only_be_moved_with_shift_and_never_a_link(ShelfItemKind kind, bool isShiftDown, DragDropEffects expected) =>
        Assert.Equal(expected, DragOutRules.GetAllowedEffects(kind, isShiftDown));

    [Theory]
    [InlineData(DragDropEffects.Copy, true, true)]
    [InlineData(DragDropEffects.Copy, false, false)]
    [InlineData(DragDropEffects.Link, true, true)]
    [InlineData(DragDropEffects.Link, false, false)]
    [InlineData(DragDropEffects.Move, true, true)]
    [InlineData(DragDropEffects.Move, false, true)]
    [InlineData(DragDropEffects.None, true, false)]
    [InlineData(DragDropEffects.None, false, false)]
    public void Copying_depends_on_the_setting_and_moving_always_removes_it(DragDropEffects effect, bool removeAfterDrag, bool expected) =>
        Assert.Equal(expected, DragOutRules.ShouldRemove(effect, exists: true, removeAfterDrag));

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void If_the_file_is_gone_it_was_moved_even_if_Explorer_answers_none(bool removeAfterDrag) =>
        Assert.True(DragOutRules.ShouldRemove(DragDropEffects.None, exists: false, removeAfterDrag));
}
