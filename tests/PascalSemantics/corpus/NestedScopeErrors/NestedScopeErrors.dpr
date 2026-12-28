program NestedScopeErrors;
{ A type an ancestor nests, named bare in a class's declaration (a field's type, a method's parameter's) or in a method
  implementation's heading, E2003 as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: A Unit's Type Before an Inherited
  Nested Type of Its Name"): a declaration looks names up in the unit, the class's own members and the units used, never
  an ancestor's members. Qualified, or in a method's body, it is found. Each case names another type, since dcc64 reports
  a name's later uses as E2005 once it has reported it undeclared. dcc64 also reports what follows from these errors
  (E2037 at Take's implementation, whose heading no longer matches, and E2065 for Take and Sort), which npas does not. }

uses NestedScopeBase;

type
  TDerived = class(TBase)
  private
    FKind: TKind;
    FFine: TBase.TKind;
  public
    procedure Take(M: TMode);
    procedure Sort(S: TBase.TSort);
    procedure Fine(K: TBase.TKind);
  end;

procedure TDerived.Take(M: TBase.TMode);
begin
end;

procedure TDerived.Sort(S: TSort);
begin
end;

procedure TDerived.Fine(K: TBase.TKind);
var
  Local: TKind;
begin
  Local := K;
  FFine := Local;
end;

begin
end.
