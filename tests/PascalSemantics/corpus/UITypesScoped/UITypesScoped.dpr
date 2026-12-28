program UITypesScoped;
{ System.UITypes' enumerations that the VCL takes are scoped, as Delphi's (TO-DO-PAS "Native Pascal: System.UITypes for
  the VCL"): a member named through its type, or through a constant declared as the VCL's units declare them, and not
  bare (the four older ones, TMsgDlgType, TMsgDlgBtn, TMouseButton and TFontStyle, are not scoped in Native Pascal,
  unlike Delphi's). Delphi's dcc64 37.0 reports the same errors at the same lines. }

uses
  System.UITypes;

const
  caFree = System.UITypes.TCloseAction.caFree;

var
  Action: TCloseAction;
  Mode: TDragMode;
  Code: TScrollCode;
begin
  Action := caFree;
  Action := TCloseAction.caHide;
  Mode := dmAutomatic;
  Code := scTrack;
  Code := TScrollCode.scTop;
end.
