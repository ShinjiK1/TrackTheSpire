using BaseLib.Utils;
using Godot;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Combat;


namespace TrackTheSpire.TrackTheSpireCode.UI;

public partial class AdditionalHoverTips : Control
{
    public static AddedNode<NCard, AdditionalHoverTips> Node = new((card) =>
    {
        //Would suggest loading a scene rather than this manual node setup
        var control = new AdditionalHoverTips();

        var tex = ResourceLoader.Load<Texture2D>("res://TrackTheSpire/images/image.png");

        var size = tex.GetSize();
        var texRect = new TextureRect();
        texRect.Name = tex.ResourcePath;
        texRect.Size = new(50, 50);
        texRect.Texture = tex;
        texRect.PivotOffset = size / 2f;
        texRect.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
        texRect.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
        texRect.MouseFilter = MouseFilterEnum.Ignore;

        control.Size = new(50, 50);
        control.Position = new(-126, -231);
        control.AddChild(texRect);

        var label = new Label { Text = "1" };
        label.SetAnchorsAndOffsetsPreset(LayoutPreset.Center);
        control.AddChild(label);

        //For cards specifically, this is necessary to use the CardContainer instead of the NCard parent node, 
        //which does not receive all the transforms.
        var cardContainer = card.GetChild(0)!;
        cardContainer.AddChild(control);

        //Changing position to before the star icon node.
        cardContainer.MoveChild(control, cardContainer.GetNode("%StarIcon").GetIndex());

        return control;
    });
}
