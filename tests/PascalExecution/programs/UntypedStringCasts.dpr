program UntypedStringCasts;
{ string(X) of an untyped parameter, as dcc64 37.0 compiles it (TO-DO-PAS "Native Pascal: string(X) of an Untyped
  Parameter, as dcc64"; the Language Reference's section 16, item 227 removed): the caller's string read, its length,
  joined, compared and given to a routine, a var one assigned and its character written, in its routine and in a routine
  nested in it; beside it Integer(X), a record's, an object's, an AnsiString's, a Double's and a WideString's typecast of
  one. Written for these checks; dcc64 37.0's output at -O0 and -O2. }
{$APPTYPE CONSOLE}
uses
  System.SysUtils;

type
  TRec = record
    A: Integer;
    S: string;
  end;
  TThing = class
    Name: string;
  end;

procedure ShowConst(const X; const Y);
begin
  WriteLn('string: ', string(X), ' len ', Length(string(X)));
  WriteLn('Integer of Y: ', Integer(Y));
end;

procedure ChangeVar(var X);
begin
  WriteLn('before: ', string(X));
  string(X) := string(X) + '!';
  string(X)[1] := 'J';
  WriteLn('after: ', string(X));
end;

procedure Nested(const X; var Y);

  procedure Inner;
  begin
    WriteLn('inner string: ', string(X));
    string(Y) := 'set by inner';
    WriteLn('inner Y: ', string(Y), ' ', Length(string(Y)));
  end;

begin
  Inner;
  WriteLn('outer Y: ', string(Y));
end;

procedure Others(const R; const O; const A; const D; const W);
begin
  WriteLn('TRec: ', TRec(R).A, ' ', TRec(R).S);
  WriteLn('TThing: ', TThing(O).Name);
  WriteLn('AnsiString: ', AnsiString(A));
  WriteLn('Double: ', Double(D):0:2);
  WriteLn('WideString: ', WideString(W));
end;

procedure Uses2(const X);
var
  S: string;
begin
  S := 'pre-' + string(X);
  WriteLn(S);
  if string(X) = 'hello' then WriteLn('equal');
  WriteLn(Pos('l', string(X)));
  WriteLn(UpperCase(string(X)));
end;

var
  S, T: string;
  N: Integer;
  R: TRec;
  O: TThing;
  A: AnsiString;
  D: Double;
  W: WideString;
begin
  S := 'hello';
  N := 42;
  ShowConst(S, N);
  T := 'world';
  ChangeVar(T);
  WriteLn('caller: ', T);
  T := 'x';
  Nested(S, T);
  WriteLn('caller T: ', T);
  R.A := 7;
  R.S := 'rec';
  O := TThing.Create;
  O.Name := 'thing';
  A := 'ansi';
  D := 2.5;
  W := 'wide';
  Others(R, O, A, D, W);
  O.Free;
  Uses2(S);
end.

(* Output:
string: hello len 5
Integer of Y: 42
before: world
after: Jorld!
caller: Jorld!
inner string: hello
inner Y: set by inner 12
outer Y: set by inner
caller T: set by inner
TRec: 7 rec
TThing: thing
AnsiString: ansi
Double: 2.50
WideString: wide
pre-hello
equal
3
HELLO
*)
