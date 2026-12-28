program InitializeCountErrors;

{ Initialize and Finalize with a count, as dcc64 37.0 checks them (TO-DO-PAS "Native Pascal: Initialize and Finalize
  With a Count, as dcc64", its probes): a count of any integer type taken; E2008 for one of another type (a character, a
  string, a real, a Boolean, an enumeration, a pointer, nil, a Variant), after the first argument's own errors; E2197 for
  a first argument that is no variable (in parentheses, a const parameter, a typed constant, a true constant, an
  expression) once dcc64 has read it, at the comma before the count, the count's E2008 left out within 10 columns of it
  (flood control) and given where it is further on or on a later line; H2243 for a type that needs neither, after them.
  Written for these checks; dcc64 37.0's lines. }

{$APPTYPE CONSOLE}

type
  TE = (Red, Green);

const
  TC: string = 'a';
  CC = 'abc';

procedure Constants(const S: string; const A: array of string);
begin
  Finalize(S,
    1);
  Finalize(S, 'a');
  Finalize(A[0],
    1);
  Finalize(CC,
    1);
end;

var
  S: string;
  I: Integer;
  D: Double;
  E: TE;
  V: Variant;
  Ch: Char;
  P: Pointer;
  B: Boolean;
  W: Byte;
  C: Cardinal;
  L: Int64;
begin
  D := 1; E := Red; V := 1; Ch := 'a'; P := nil; B := False; W := 1; C := 1; L := 1;
  Finalize(S, W);
  Finalize(S, C);
  Initialize(S, L);
  Initialize(S, 1 + 2);
  Finalize(S, Ord('a'));
  Finalize(S, High(Int64));
  Finalize(S, 'a');
  Finalize(S, 1.5);
  Finalize(S, True);
  Finalize(S, nil);
  Finalize(S, E);
  Finalize(S, V);
  Finalize(S, D);
  Initialize(S, Ch);
  Initialize(S, P);
  Initialize(S, B);
  Initialize(S, 'abc');
  Initialize(I,
    'a');
  Finalize(I, 2.0);
  Initialize((S),
    'a');
  Finalize((S), 2.0);
  Finalize((I), 'a');
  Finalize((I),
    'a');
  Finalize((S), 1.0 + 2.0 + 3.0 + 4.0);
  Finalize((S), Missing);
  Finalize((S)
    , 1);
  Finalize(TC,
    1);
  Finalize(TC, 'a');
  Finalize(S + 'x',
    1);
  Initialize(Missing,
    'a');
  Initialize(Missing,
    1);
end.
