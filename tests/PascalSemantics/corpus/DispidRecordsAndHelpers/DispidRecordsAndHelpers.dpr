program DispidRecordsAndHelpers;

{$APPTYPE CONSOLE}

// dispid on a method of an old-style object type, a record or a helper, as dcc64 37.0 takes it (TO-DO-PAS "Native
// Pascal: dispid Where dcc64 Takes It, and E2185 in a Record or a Helper"): where its order would take it, E2185 at the
// method's place, dispid then a field's name (E2169, E2599 in a helper), as outside a class's automated section (the
// corpus's DispidPlaces). dcc64's lines. Written for these checks.

type
  TRec = record
    X: Integer;
  end;

  TO1 = object
    procedure O1; dispid 1;
    procedure O2; virtual; dispid 2;
  end;

  TR = record
    procedure R1; dispid 1;
    procedure R2; inline; dispid 2;
  end;

  TRH = record helper for TRec
    procedure H1; dispid 1;
  end;

  TCH = class helper for TObject
    procedure H2; overload; dispid 2;
  end;

procedure TO1.O1; begin end;
procedure TO1.O2; begin end;
procedure TR.R1; begin end;
procedure TR.R2; begin end;
procedure TRH.H1; begin end;
procedure TCH.H2; begin end;

begin
end.
