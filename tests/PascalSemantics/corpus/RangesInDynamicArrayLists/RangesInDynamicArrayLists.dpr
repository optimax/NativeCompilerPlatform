program RangesInDynamicArrayLists;

{ Ranges in a bracketed list where a dynamic array is expected (TO-DO-PAS "Native Pascal: Ranges in a Dynamic Array's
  Bracketed List"): dcc64 37.0 takes the list as a set, E2010 naming the array's type and 'Set', given to a variable, a
  field, a property, Result, Exit, an inline variable, a typed constant, an initialized variable, a parameter and an
  element of an array of arrays; E2250 where the overloads take no set; E2008 beside + of a dynamic array; after an
  undeclared name's E2003 in it, alone where the set's elements are in error ('AnsiChar' and 'Integer', E2001); on the
  line of the token after the list; sets of ranges taken where sets are. }

{$APPTYPE CONSOLE}

type
  TBytes = array of Byte;
  TColor = (Red, Green, Blue);
  TRec = record
    D: TArray<Integer>;
  end;
  TObj = class
    FD: TArray<Integer>;
    property PD: TArray<Integer> read FD write FD;
  end;

const
  C1: TArray<Integer> = [1..3];
  C2: TArray<Integer> = [Missing1..3, 4, 5, 6, 7, 8, 9];
  C3: TArray<string> = ['a'..'b'];

var
  G1: TArray<Integer> = [1, 2..3];

procedure TakeDyn(const A: TArray<Integer>);
begin
end;

procedure TakeOver(const A: TArray<Integer>); overload;
begin
end;

procedure TakeOver(const A: string); overload;
begin
end;

function Make: TArray<Integer>;
begin
  Result := [1..2];
end;

function Make2: TArray<Integer>;
begin
  Exit([1..2]);
end;

var
  D: TArray<Integer>;
  B: TBytes;
  E: TArray<TColor>;
  C: TArray<Char>;
  DD: TArray<TArray<Integer>>;
  R: TRec;
  O: TObj;
  I: Integer;
begin
  D := [1..3];
  D := [1, 2..3];
  B := [253..255, 0..1];
  E := [Red..Blue];
  C := ['a'..'c'];
  D := [1,
    2..3,
    4];
  D := ['x', 1..2, 3, 4, 5, 6, 7];
  D := [1..2, 'x'];
  D := [1.5, 1..2];
  D := [Missing2..2];
  D := [1..Missing3];
  D := [1..2]; D := [3..4];
  D := [5..6]; D := 'x';
  D := D + [4..5];
  D := [4..5] + D;
  TakeDyn([1, 2..3]);
  TakeDyn(
    [1..2]
  );
  TakeOver([1..2]);
  DD := [[1..2]];
  R.D := [1..2];
  O.PD := [1..2];
  var V: TArray<Integer> := [1..3];
  for I in [1..3] do
    if I in [2..3, 5] then
      Writeln(I);
  D := [1, 2, 3];
  Writeln(Length(D), V[0]);
end.
