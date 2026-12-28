program SystemArgumentsPastError;
{ A System routine's arguments, as dcc64 37.0 checks them (TO-DO-PAS "Native Pascal: A System Routine's Arguments Checked
  Past One in Error"): one by one as it reads them, an argument in error passed over, so that an argument's own errors
  come after the checks of the arguments before it (Copy('abc', 'x', Missing) is E2008, then E2003; Copy(Missing, 'x', 1)
  E2003, then E2008). Inc and Dec of a real or a string E2064, of an object or a record E2015, of an untyped pointer
  E2001, of another value no ordinal E2008; Copy of a string, a character or a dynamic array (E2008 for others), from an
  index of a count, integers (E2008), Copy(S) E2035; Delete of a string or a dynamic array (E2008), Insert of a string's
  or a character's value into a string, of an element, an array of its type or a bracketed list of elements into a
  dynamic array (E2008, E2010 'Char' and 'array of Integer', 'Literal list' and 'array of Integer'),
  their indexes and counts integers (E2008), their strings variables (E2197 at the closing parenthesis); Pos of strings
  or characters and an integer, else E2250. Written for these checks. }

{$APPTYPE CONSOLE}

type
  TSet = set of 0..7;
  TEn = (eA, eB);
  TRec = record A: Integer; end;
  TArr = array[0..3] of Integer;

const
  KS = 'abc';
  TS: string = 'abc';

var
  B: Boolean;
  L: Integer;
  S: string;
  R: Double;
  St: TSet;
  D: array of Integer;
  C: Char;
  O: TObject;
  E: TEn;
  P: Pointer;
  PI: ^Integer;
  Rec: TRec;
  A: TArr;
  SS: ShortString;
  AS_: AnsiString;

procedure PastError;
begin
  S := Copy('abc', 'x', Missing1);
  S := Copy('abc',
    'x',
    Missing2);
  S := Copy('abc',
    Missing3,
    'x');
  S := Copy(Missing4,
    'x',
    1);
  S := Copy(R,
    1,
    2);
  Inc(S,
    Missing5);
  SetLength(R,
    Missing9);
  Writeln(St,
    Missing15,
    D);
  Writeln(Missing16,
    St);
  L := Pos(Missing18,
    1);
  Delete(S,
    'x',
    Missing22);
  Insert(1,
    S,
    Missing23);
  Delete(S,
    Missing24,
    'x');
  Delete(Missing25,
    'x',
    1);
  Insert(Missing26,
    L,
    1);
  Insert('a',
    Missing27,
    'x');
  Dec(Missing28,
    'x');
  Inc(PI,
    Missing29);
  Include(St,
    Missing30);
end;

procedure IncDec;
begin
  Inc(R);
  Inc(O);
  Inc(B);
  Inc(C);
  Inc(E);
  Inc(P);
  Inc(PI);
  Dec(R);
  Inc(S, 2);
  Inc(R
    );
  Inc(S
    );
  Inc(O
    );
  Inc(P
    );
  Inc(Rec
    );
  Inc(St
    );
  Dec(R,
    1);
  Inc(A
    );
  Dec(L,
    'x');
  Inc(PI,
    'x');
end;

procedure Copies;
begin
  S := Copy(D, 1, 2);
  S := Copy('abc', 1, 'x');
  S := Copy(C, 1, 2);
  S := Copy(S, 1.5, 2);
  S := Copy(S, B, 2);
  S := Copy(L, 1, 2);
  S := Copy(S, 1);
  S := Copy(S);
  D := Copy(D);
  D := Copy(D, 1);
  S := Copy(L,
    1, 1);
  S := Copy(S,
    'a', 1);
  S := Copy(S, 1,
    R);
  S := Copy(A, 1, 1);
end;

procedure Deletes;
begin
  Delete(S, 'x', 1);
  Delete(L, 1, 2);
  Delete('abc', 1, 2);
  Delete(D, 1, 2);
  Delete(S, 1, 'x');
  Delete(L,
    1, 1);
  Delete(SS, 1, 1);
  Delete(AS_, R, 1);
  Delete('abc',
    1,
    1
    );
  Delete(KS,
    1,
    1
    );
  Delete(TS,
    1,
    1
    );
end;

procedure Inserts;
begin
  Insert(1, S, 1);
  Insert('a', L, 1);
  Insert('a', S, 'x');
  Insert('a', 'b', 1);
  Insert(1, D, 0);
  Insert('a',
    L, 1);
  Insert(S, S,
    'x');
  Insert(1,
    S, 1);
  Insert('a', D, 0);
  Insert([7, 8], D, 0);
  Insert(D, D, 0);
  Insert([], D, 0);
  Insert(['a'], D, 0);
  Insert(C, S, 1);
  Insert('a',
    'b',
    1
    );
  Insert('a',
    KS,
    1
    );
end;

procedure Positions;
begin
  L := Pos(1, 2);
  L := Pos('a', 2);
  L := Pos(1, 'a');
  L := Pos('a', 'b', 'c');
  L := Pos(C, S);
  L := Pos(SS, AS_);
end;

begin
end.
