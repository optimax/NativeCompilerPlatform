program TooManyErrors;

{ dcc64 37.0 counts every error it finds, its parser's and its binding's, those its flood control leaves out too, and
  stops at the 101st with E2226 at its place, a fatal error after which nothing more is reported (TO-DO-PAS "Native
  Pascal: A for-in List's Later Element of Another Type, and E2226 After Too Many Errors, as dcc64"): here a for-in
  list's 70 misfits, one of them reported, ten lines of two errors close together, each line's second left out, and a
  set's list whose eleventh misfit is the 101st error. Written for these checks. }

type
  TThing = class
    procedure Walk;
  end;

var
  I: Integer;
  CS: set of AnsiChar;

procedure TThing.Walk;
var
  C: Char;
begin
  for C in ['a',
    1, 2, 3, 4, 5, 6, 7, 8, 9, 10,
    11, 12, 13, 14, 15, 16, 17, 18, 19, 20,
    21, 22, 23, 24, 25, 26, 27, 28, 29, 30,
    31, 32, 33, 34, 35, 36, 37, 38, 39, 40,
    41, 42, 43, 44, 45, 46, 47, 48, 49, 50,
    51, 52, 53, 54, 55, 56, 57, 58, 59, 60,
    61, 62, 63, 64, 65, 66, 67, 68, 69, 70
    ] do
    WriteLn(C);
end;

procedure Pairs;
begin
  I := 'a'; I := 'b';
  I := 'a'; I := 'b';
  I := 'a'; I := 'b';
  I := 'a'; I := 'b';
  I := 'a'; I := 'b';
  I := 'a'; I := 'b';
  I := 'a'; I := 'b';
  I := 'a'; I := 'b';
  I := 'a'; I := 'b';
  I := 'a'; I := 'b';
end;

begin
  CS := ['a', 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20];
  I := 'z';
  Pairs;
end.
