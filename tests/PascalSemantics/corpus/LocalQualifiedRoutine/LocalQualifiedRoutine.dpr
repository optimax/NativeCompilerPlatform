program LocalQualifiedRoutine;

{$APPTYPE CONSOLE}

// A routine's local routine whose heading has a qualified name, read as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: A
// Record Helper's Missing end Before a Type, and an Enumeration Among a Field's Names, as dcc64", its probes): "';' expected
// but '.' found" at its first dot whatever the name before it names, a class with that method included, the routine then
// named by that name, the rest of its heading skipped, so that a second one of that name is E2004; a helper's methods
// implemented among the declarations of the routine its method's heading became, after the helper's end came early,
// E2004 too, the program's block that routine's, and the helper's method E2065. dcc64's lines. Written for these checks.

type
  TC = class
    procedure M;
  end;

procedure TC.M; begin end;

procedure P;
  procedure TC.M; begin end;
  procedure C.D; begin end;
  procedure C.E; begin end;
begin
end;

type
  TR = record
    J: Integer;
  end;
  TH = record helper for TR
    procedure A;
    TBar = Integer;
    end;
    procedure B;

procedure TH.A; begin end;
procedure TH.B; begin end;

var
  J: Integer;
begin
  J := 'a';
end.
