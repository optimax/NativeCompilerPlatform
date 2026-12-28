program ZeroTimeLoops;

{$APPTYPE CONSOLE}

// H2135 as dcc64 37.0 gives it: a for loop whose constant bounds it runs zero times between, at the token after its
// last bound, whatever errors came before but not where its header has one; a while loop whose condition is the
// constant False at its routine's end, where no error came before, not in a deleted for loop.

const
  N = 0;

type
  TColor = (Red, Green);
  TRec = record
    A: Integer;
  end;

procedure Counts;
var
  I: Integer;
  B: Byte;
begin
  for I := 2 to 1 do
    WriteLn(I);
  for I := 1 downto 2 do
    WriteLn(I);
  for I := 1 to N do
    WriteLn(I);
  for I := 1 to 1 do
    WriteLn(I);
  while False do
    WriteLn(0);
  while (1 >
    2) do
    WriteLn(0);
  for B := 300 to 1 do
    WriteLn(B);
  I := 0;
  B := 0;
  WriteLn(I, B);
end;

procedure Ordinals;
var
  C: Char;
  B: Boolean;
  E: TColor;
begin
  for C := 'z' to 'a' do
    WriteLn(C);
  for B := True to False do
    WriteLn(B);
  for E := Green to
    Red do
    WriteLn(Ord(E));
  C := 'a';
  B := C = 'a';
  E := Red;
  WriteLn(C, B, Ord(E));
end;

procedure Inside;
var
  I: Integer;
begin
  for I := 2 to 1 do
    while False do
      WriteLn(I);
  {$HINTS OFF}
  for I := 3 to 1 do
    WriteLn(I);
  {$HINTS ON}
  I := 0;
  WriteLn(I);
end;

procedure AfterAnError;
var
  R: TRec;
  I: Integer;
begin
  I := 'a';
  for I := 2 to 1 do
    WriteLn(I);
  for R.Missing := 'a' to 2 do
    WriteLn(I);
  while False do
    WriteLn(0);
  for I := 'z' to 'a' do
    WriteLn(I);
  for I := 5 to
    'a' do
    WriteLn(I);
end;

var
  I: Integer;
begin
  for I := 5 downto 6 do
    WriteLn(I);
  while 1 > 2 do
    WriteLn(0);
  I := 0;
  WriteLn(I);
end.
