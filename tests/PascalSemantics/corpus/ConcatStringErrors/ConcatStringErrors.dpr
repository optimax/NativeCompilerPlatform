program ConcatStringErrors;

{ Concat of strings, its arguments checked as dcc64 37.0 checks them (TO-DO-PAS "Native Pascal: Concat of Strings
  Checked as dcc64's", its probes), joined one after another as + joins two operands: a long string beside a value of
  another kind E2010 naming the string's type first, then W1058 where the string is the earlier operand, of a UTF-16
  string type and no constant; a bracketed list there named 'procedure, untyped pointer or untyped parameter'; a Char
  that is no constant beside a value of another kind W1058, then E2008; an object beside a character or an untyped
  pointer beside an integer E2015; other operands E2008; one argument of another kind is of its type (S := Concat(I)
  E2010 'string' and 'Integer'); a refused Concat nothing more after it. Written for these checks. }

{$APPTYPE CONSOLE}

type
  TInts = array of Integer;
  TRec = record X: Integer; end;

var
  A: TInts;
  S: string;
  AS1: AnsiString;
  SS: ShortString;
  W: WideString;
  C: Char;
  AC: AnsiChar;
  I: Integer;
  R: Double;
  P: Pointer;
  PC: PChar;
  O: TObject;
  V: Variant;
  RC: TRec;
  B: Boolean;
  CA: array[0..2] of Char;

begin
  S := Concat('x', 5);
  S := Concat('x', A);
  S := Concat(S, A);
  S := Concat(S, ['a']);
  S := Concat('x', ['a']);
  S := Concat(S, 5);
  S := Concat(S, I);
  S := Concat(S, R);
  S := Concat(S, P);
  S := Concat(S, PC);
  S := Concat(S, O);
  S := Concat(S, V);
  S := Concat(S, RC);
  S := Concat(S, B);
  S := Concat(S, nil);
  S := Concat(I, S);
  S := Concat(5, S);
  S := Concat(C, I);
  S := Concat(SS, A);
  S := Concat(AS1, A);
  S := Concat(S, S, A);
  S := Concat(S, 'x', 5);
  S := Concat(I);
  S := Concat(S, [1]);
  S := Concat('ab', 5);
  S := Concat(I, 5);
  S := Concat(I, R);
  S := Concat(B, B);
  S := Concat(5, 6);
  S := Concat(C, 5);
  S := Concat(5);
  S := Concat(R);
  S := Concat(nil);
  S := Concat(C);
  S := Concat(S, I, A);
  S := Concat(I, I, S);
  S := Concat(SS, 5);
  S := Concat(AC, 5);
  S := Concat(B);
  S := Concat(SS, ['a']);
  S := Concat(C, ['a']);
  S := Concat(S + 'x', 5);
  S := Concat([1], S);
  S := Concat(['a'], 'b');
  S := Concat(O);
  S := Concat(S, A, 5);
  S := Concat(W, 5);
  S := Concat(S, C, 5);
  S := Concat('a', 'b', 5);
  S := Concat(C, C, 5);
  S := Concat(S, [1], 5);
  S := Concat(S, [1] + [2]);
  S := Concat('ab', ['a']);
  S := Concat('ab', A);
  S := Concat(W, 'x', 5);
  S := Concat(SS, SS, 5);
  S := Concat(S, CA);
  S := Concat(C, O);
  S := Concat(P, 5);
  S := Concat(I, ['a']);
  S := Concat(O, S);
  I := Concat(S, A);
  I := Concat(5);
  S := Concat(C, 'x', 5);
  S := Concat('x', C, 5);
end.
