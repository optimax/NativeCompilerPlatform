program OpenArrayIndexErrors;

{ An open array's and an array of const's index, as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: E2010 for an Open
  Array's Index"): a value of any integer type; any other, a variant's among them, E2010 naming the index type '.'; a
  procedure's call as a value given to it is named; a function's or a procedural value's call is an integer; an integer
  constant below 0 or beyond an Int64 is E1012. }

{$APPTYPE CONSOLE}

type
  TColor = (Red, Green, Blue);
  TFunc = function: Integer;

procedure Q;
begin
end;

function F: Integer;
begin
  Result := 0;
end;

procedure P(const A: array of Integer; var B: array of Char; const C: array of const; D: array of string);
var
  I: Integer;
  L: Int64;
  U: UInt64;
  W: Word;
  S: ShortInt;
  E: TColor;
  Ch: Char;
  V: Variant;
  Bo: Boolean;
  G: TFunc;
begin
  I := A['a'];
  I := A[L];
  I := A[True];
  I := A[U];
  I := A[Red];
  I := A[W];
  I := A['abc'];
  I := A[S];
  I := A[V];
  I := A[F];
  Ch := B[Ch];
  I := A[G];
  I := C['a'].VInteger;
  I := A[0];
  D['a'] := '';
  I := A[9223372036854775807];
  I := A[-1];
  I := A[5000000000];
  I := A[E];
  I := A[I];
  I := A[Bo];
  I := A[I];
  I := A[Ch];
  I := A[I];
  I := A[10000000000000000000];
  I := A[I];
  I := A[Q];
  I := A[I];
  I := C[-1].VType;
  I := A[I];
  I := A[Low(Integer)];
end;

begin
end.
