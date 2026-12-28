program RecordLibUser;

{ RecordLib's routines of records passed by reference, imported by external (TO-DO-PAS "Native Pascal: exports and Method
  Code of By-Reference Records"): each given the caller's variable, as dcc64 37.0 passes it, what the library writes
  through its address reaching it. }

{$APPTYPE CONSOLE}

type
  TBox = record
    Left, Top, Right, Bottom: Integer;
  end;

  TSmall = record
    A, B: Integer;
  end;

function Area(const R: TBox): Integer; stdcall; external 'RecordLib.dll';
procedure Grow(const R: TBox); stdcall; external 'RecordLib.dll';
function BoxAt(const R: TBox; P: Pointer): Boolean; stdcall; external 'RecordLib.dll';
function SumSmall(const R: TSmall): Integer; external 'RecordLib.dll';
function SmallAt(const R: TSmall; P: Pointer): Boolean; external 'RecordLib.dll';
procedure Bump(const [Ref] R: TSmall); stdcall; external 'RecordLib.dll';

var
  B: TBox;
  S: TSmall;
begin
  B.Left := 1;
  B.Top := 2;
  B.Right := 4;
  B.Bottom := 7;
  WriteLn('area ', Area(B));
  Grow(B);
  WriteLn('grown ', B.Right);
  WriteLn('box at ', BoxAt(B, @B));
  S.A := 20;
  S.B := 22;
  WriteLn('sum ', SumSmall(S));
  WriteLn('small at ', SmallAt(S, @S));
  Bump(S);
  WriteLn('bumped ', S.A);
end.

(* DLLs: RecordLib *)

(* Output:
area 15
grown 14
box at TRUE
sum 42
small at TRUE
bumped 21
*)
