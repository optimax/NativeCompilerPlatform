program PointerToClassOf;

{$APPTYPE CONSOLE}

{ ^ followed by what is no type's name is read as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: class of as a Typed
  Constant's Type, ^class of, and an Anonymous Class Body to the Program's End, as dcc64", its probes), each error on
  dcc64's line: "Identifier expected" at the token, which is skipped with the tokens after it up to an identifier, the
  pointer's type then (^class of TObject is ^TObject, ^(A) is ^A, its E2003 at the type section's end); a declaration
  section's word, end and begin stop the skip, and so does a semicolon but in a type's declaration, where the identifier
  on the next line is read past it ("';' expected" at the token after it). There a token other than a semicolon after
  that name, end among them, is "';' expected", by dcc64's rule for errors close together; end then ends the program's
  declarations, the block's end missing its dot, the declarations and the block after it read once more and bound as
  the program's. ^ takes string and file. }

type
  PK = ^class of TObject;
  PA = ^array of Integer;
  PS = ^set of Byte;
  PE = ^(A);
  PC = ^class;
  T1 = Integer;
  PY = ^class of TObject Y;
  PU = ^class X;
  P2 = ^string;
  P3 = ^file;
  P4 = ^1..2;
  T2 = Integer;
  PT = ^type Integer;
  P5 = ^string;
  TR = record
    F: ^class of TObject;
    G: Integer;
  end;
  PD = ^dispinterface end;

var
  CP: ^class of TObject;
  I: Integer;
  Q: ^class;
  R, S: Integer;
  V: TR;
  P: PK;

begin
  P := nil;
  CP := P;
  I := 1;
  R := I;
  S := V.G;
  WriteLn(R + S);
  Missing := 1;
end.
