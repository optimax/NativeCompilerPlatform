program FileConstantReadOn;
{ What dcc64 37.0 reads after a value given to a record constant's file field (TO-DO-PAS "Native Pascal: FilePos and
  FileSize of a Text File, as dcc64"; the Language Reference's section 16, item 30, removed): after its E2071 the
  declaration ends at the next semicolon in it, and what follows is read as the section's declarations, written on later
  lines: G: ()) "Identifier expected but ')' found", B: 2) a typed constant B of a subrange, "'..' expected but ')'
  found", which a later B redeclares (E2004), Y1: Integer = 7 a typed constant, no constant expression (E2026); in a
  nested record constant, an array constant of records, an initialized variable and a routine's constants; a constant's
  declaration skipped up to its semicolon after an error in it, as a variable's, the section going on after it. Written
  for these checks; dcc64 37.0's lines. }
{$APPTYPE CONSOLE}
type
  TRec = record
    A: Integer;
    F: file;
    G: Text;
    B: Integer;
  end;
  TRec2 = record
    T: Text;
  end;
  TRec3 = record
    R: TRec2;
    B: Integer;
  end;
  TArrRec = array[0..1] of TRec;

const
  C1: TRec = (A: 1; F: 5;
    G: ());
  C2: Integer = 3;
  C3: TRec = (A: 1;
    F: ();
    B: 2);
  C4: TRec = (A: 1; F: ();
    B: 2);
  C5: TRec3 = (R: (T: ());
    E: 2);
  C6: TRec2 = (T: ());
  C7: TRec = (A: 1; F: 5; G: ()); X1: Integer = 1;
  X1: Integer = 2;
  C8: TRec = (A: 1; F: 5; Y1: Integer = 7;
    D: 2);
  C9: Integer = Y1;
  C10: TArrRec = ((A: 1; F: ()), (A: 2;
    H: 3));
  C11: Integer = 4;
  K1: ());
  K2: Integer = 5;
  K3: 2);
  K4: Integer = 6;

var
  V1: TRec = (A: 1; F: ();
    B: 2);
  V2: Integer;

procedure P;
const
  L1: TRec = (F: 'a';
    Z: Integer = 4;
    A: 1);
begin
  Writeln(Z);
end;

begin
  Writeln(C2, C9, C11, K2, K4, V2);
  P;
end.
