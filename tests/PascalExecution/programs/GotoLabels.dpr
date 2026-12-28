program GotoLabels;
{ goto and labels (TO-DO-PAS "Native Pascal: goto and Labels"), as Delphi's: labels of digits and of identifiers,
  declared in a routine's label section and set at its statements; a goto back and forward, out of loops (a for loop's,
  a while loop's, a repeat loop's, nested), out of an if, a case's branch and a with statement, within a try statement's
  body and within an except clause; out of a for-in loop over a record's enumerator (one that is freed or finalized is
  dcc64 37.0's E2127, TO-DO-PAS "Native Pascal: E2127 for a goto Out of a Block With Inline Variables"); in a routine
  with a string, which is released; and a label at a block's end. }
uses
  SysUtils;

type
  TPoint = record
    X, Y: Integer;
  end;

  TCounter = record
  private
    FIndex: Integer;
  public
    function MoveNext: Boolean;
    property Current: Integer read FIndex;
  end;

  TCounted = record
    function GetEnumerator: TCounter;
  end;

function TCounter.MoveNext: Boolean;
begin
  Inc(FIndex);
  Result := FIndex <= 10;
end;

function TCounted.GetEnumerator: TCounter;
begin
  Result.FIndex := 0;
end;

procedure Backward;
label
  Again;
var
  I: Integer;
begin
  I := 0;
Again:
  Inc(I);
  Write(' ', I);
  if I < 5 then
    goto Again;
  WriteLn;
end;

procedure Forward(Skip: Boolean);
label
  1, 2;
begin
  if Skip then
    goto 1;
  WriteLn('not skipped');
  goto 2;
1:
  WriteLn('skipped');
2:
end;

function Find(Target: Integer): string;
label
  Found, Done;
var
  I, J: Integer;
begin
  for I := 1 to 9 do
  begin
    J := 1;
    while J <= 9 do
    begin
      if I * J = Target then
        goto Found;
      Inc(J);
    end;
  end;
  Result := 'none';
  goto Done;
Found:
  Result := IntToStr(I) + '*' + IntToStr(J);
Done:
end;

function Classify(N: Integer): string;
label
  Small, Out;
var
  P: TPoint;
begin
  Result := '';
  case N of
    0..9:
      goto Small;
    10..99:
      begin
        Result := 'medium';
        goto Out;
      end;
  end;
  P.X := N;
  with P do
  begin
    Y := X * 2;
    if Y > 1000 then
    begin
      Result := 'huge';
      goto Out;
    end;
  end;
  Result := 'large';
  goto Out;
Small:
  Result := 'small';
Out:
  Result := Result + '!';
end;

procedure Repeated;
label
  Leave;
var
  I: Integer;
  S: string;
begin
  I := 0;
  S := 'x';
  repeat
    Inc(I);
    S := S + 'y';
    if I = 3 then
      goto Leave;
  until False;
Leave:
  WriteLn(S, ' ', I);
end;

procedure InTry;
label
  Retry, Handled;
var
  Tries: Integer;
begin
  Tries := 0;
  try
  Retry:
    Inc(Tries);
    if Tries < 3 then
      goto Retry;
    WriteLn('tries ', Tries);
  finally
    WriteLn('finally');
  end;
  try
    raise TObject.Create;
  except
    goto Handled;
    WriteLn('not here');
  Handled:
    WriteLn('handled');
  end;
end;

procedure OutOfForIn;
label
  Stop;
var
  N: Integer;
  C: TCounted;
begin
  for N in C do
  begin
    Write(N, ' ');
    if N = 4 then
      goto Stop;
  end;
  WriteLn('not here');
Stop:
  WriteLn('stopped');
end;

label
  99;
var
  Count: Integer;
begin
  Backward;
  Forward(True);
  Forward(False);
  WriteLn(Find(42), ' ', Find(97));
  WriteLn(Classify(5), ' ', Classify(50), ' ', Classify(500), ' ', Classify(5000));
  Repeated;
  InTry;
  OutOfForIn;
  Count := 0;
99:
  Inc(Count);
  if Count < 3 then
    goto 99;
  WriteLn('main ', Count);
end.

(* Output:
 1 2 3 4 5
skipped
not skipped
6*7 none
small! medium! large! huge!
xyyy 3
tries 3
finally
handled
1 2 3 4 stopped
main 3
*)
