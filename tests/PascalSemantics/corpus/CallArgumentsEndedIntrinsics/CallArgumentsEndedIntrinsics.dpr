program CallArgumentsEndedIntrinsics;

{$APPTYPE CONSOLE}

// An intrinsic's call whose arguments end at a semicolon, as many as it takes: dcc64 37.0's "')' expected" there.

var
  J: Integer;
  S: string;
  A: array of Integer;

procedure Q;
begin
  S := Copy(S, 1;
  J := 'a';
  Inc(J, 2;
  J := 'b';
  J := Length(S;
  J := 'c';
  SetLength(A, 2;
  J := 'd';
  J := Pos('a', S;
  J := 'e';
  J := Abs(J;
  J := 'f';
  Dec(J;
  J := 'g';
  J := High(A;
  J := 'h';
  J := SizeOf(J;
  J := 'i';
end;

begin
  J := 'z';
end.
