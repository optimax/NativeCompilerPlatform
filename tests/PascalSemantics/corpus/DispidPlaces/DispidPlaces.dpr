program DispidPlaces;

{$APPTYPE CONSOLE}

// dispid on a method, as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: dispid Where dcc64 Takes It, and E2185 in a Record
// or a Helper"): only in a class's automated section (W1000 at automated, a deprecated symbol), after any directive there;
// elsewhere, in a class's other sections (an old-style object type's, a record's and a helper's in the corpus's
// DispidRecordsAndHelpers), where its order would take it, E2185 at the method's place (the start of its name's line, left
// out after an error before it there; at dispid after the method's E2376), dispid then a field's name (E2169); after
// abstract or final, which it may not follow, a field's name alone. dcc64's lines. Written for these checks.

type
  TRec = record
    X: Integer;
  end;

  TC = class
  protected
    procedure M1; dispid 1;
  public
    procedure M2; dispid 2;
    procedure M3; overload; dispid 3;
    procedure M4; virtual; dispid 4;
    procedure M5; inline; dispid 5;
    procedure M6; static; dispid 6;
    procedure M7; virtual; abstract; dispid 7;
    procedure M8; virtual; final; dispid 8;
    procedure M9(A: Missing1); dispid 9;
    procedure M10(A: Missing2);             dispid 10;
  automated
    procedure A1; dispid 21;
    procedure A2; overload; dispid 22;
    procedure A3; deprecated; dispid 23;
    procedure A4; virtual; dispid 24;
    function A5: Integer; dispid 25;
    procedure A7; dispid 28;
  end;

procedure TC.M1; begin end;
procedure TC.M2; begin end;
procedure TC.M3; begin end;
procedure TC.M4; begin end;
procedure TC.M5; begin end;
class procedure TC.M6; begin end;
procedure TC.M8; begin end;
procedure TC.A1; begin end;
procedure TC.A2; begin end;
procedure TC.A3; begin end;
procedure TC.A4; begin end;
function TC.A5: Integer; begin Result := 0; end;
procedure TC.A7; begin end;

begin
end.
