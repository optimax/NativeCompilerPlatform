program CutInWithObjects;

{ A with statement's object looked up in the scopes of the objects before it, as its cut is (TO-DO-PAS "Native Pascal:
  E2029 and the Statements dcc64 Skips After a Name Reported Undeclared"): with O, F.G do is no cut where F is O's
  field, as dcc64 37.0 reads it (Vcl.Graphics' with FImage, FDIB.dsbmih do); a name no scope declares there is.
  Written for these checks. }

type
  TInner = record
    G: record
      H: Integer;
    end;
  end;

  TObj = class
    F: TInner;
  end;

var
  O: TObj;
  I: Integer;

begin
  with O, F.G do
    H := 'a';
  with O, Lost.Y do
    I := 1;
  I := 'b';
end.
