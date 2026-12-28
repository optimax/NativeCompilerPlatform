program ClassOfAfterUnit;
{ A class reference whose class is named after a unit's name, as dcc64 37.0 binds it (TO-DO-PAS "Native Pascal: class
  of Where dcc64 Refuses It or Binds Its Name"): at once, no forward reference, so that a class the section declares
  after it, or one it does not know, is E2003 at its name, and E2005 for the unit's name at the token after the
  declaration; one declared before it, and one without the unit's name declared after it, are taken. }
{$APPTYPE CONSOLE}

type
  TBefore = class end;
  TGood = class of ClassOfAfterUnit.TBefore;
  TSystem = class of System.TObject;
  TForward = class of TLater;

  TEarly = class of ClassOfAfterUnit.TLater;
  TLater = class end;

type
  TUnknown = class of ClassOfAfterUnit.TNope;

var
  G: TGood;
  S: TSystem;
  F: TForward;

begin
  G := TBefore;
  S := TObject;
  F := TLater;
  WriteLn(G.ClassName, S.ClassName, F.ClassName);
end.
