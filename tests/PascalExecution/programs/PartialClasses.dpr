program PartialClasses;
{ Multi-file partial unit, partial class, generic partial class, unioned interfaces, strict private
  cross-part access, concatenated custom attributes, RTTI, initialization/finalization order, and
  implemented vs erased unimplemented partial methods — tested both from sources and via .nlib. }
uses
  System.SysUtils,
  System.Rtti,
  PartialClassUnit;

var
  Base: TBaseWidget;
  W: TWidget;
  A: IAlpha;
  B: IBeta;
  Box: TBox<Integer>;
  Ctx: TRttiContext;
  RType: TRttiType;
  Attr: TCustomAttribute;
  Prop: TRttiProperty;
  Meth: TRttiMethod;
  HasUnused: Boolean;
begin
  W := TWidget.Create(21);
  Base := W;
  WriteLn(Base.Describe);
  WriteLn(W.RunHooks);
  WriteLn('side-effects=', W.SideEffects);
  A := W;
  B := W;
  WriteLn('alpha=', A.GetAlpha, ' beta=', B.GetBeta);
  WriteLn('grew=', W.InstanceSize > TBaseWidget.InstanceSize);

  Box := TBox<Integer>.Create('num', 99);
  WriteLn(Box.Prefix, '=', Box.Item);
  Box.Free;

  Ctx := TRttiContext.Create;
  RType := Ctx.GetType(TWidget);
  for Attr in RType.GetAttributes do
    if Attr is TagAttr then
      WriteLn('attr=', TagAttr(Attr).Name);
  Prop := RType.GetProperty('LabelText');
  WriteLn('prop=', Prop.GetValue(W).AsString);
  HasUnused := False;
  for Meth in RType.GetMethods do
    if Meth.Name = 'OnUnused' then
      HasUnused := True;
  WriteLn('has-unused-rtti=', HasUnused);
  Ctx.Free;
  A := nil;
  B := nil;
end.

(* Libraries: PartialClassUnit *)

(* Output:
init:part1
init:part2
init:part3
widget:designed:42
hook:OnCreated:designed
hook:OnStatic
widget:designed:42
side-effects=0
alpha=43 beta=44
grew=TRUE
num=99
attr=part1
attr=part2
prop=widget
has-unused-rtti=FALSE
fin:part3
fin:part2
fin:part1
*)
