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
    public void Solo_se_puede_mover_con_shift_y_nunca_un_link(ShelfItemKind kind, bool isShiftDown, DragDropEffects expected) =>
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
    public void Al_copiar_depende_del_ajuste_y_al_mover_sale_siempre(DragDropEffects effect, bool removeAfterDrag, bool expected) =>
        Assert.Equal(expected, DragOutRules.ShouldRemove(effect, exists: true, removeAfterDrag));

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Si_el_archivo_ya_no_esta_se_movio_aunque_el_explorador_responda_none(bool removeAfterDrag) =>
        Assert.True(DragOutRules.ShouldRemove(DragDropEffects.None, exists: false, removeAfterDrag));
}
