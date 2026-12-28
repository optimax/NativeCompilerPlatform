program FieldLengths;
{ A field's, a global's and a var parameter's dynamic array and string measured, compared with nil and '' and with each other,
  and concatenated where they are (TO-DO-PAS "Native Pascal: System.RegularExpressions' Backtracking Speed"): Length of a plain
  place reads it again at each use rather than keeping it in a temporary, and an operator's operand is read without a retain
  where the other operand can neither call nor store. A stack grown by SetLength when its top reaches its length, as the
  regular expression engine's Push grows its own; a list walked by its fields' nil tests; a call on the right of a comparison
  that replaces the left one's field by an equal new string, which keeps the left one (its result the same whichever operand
  Delphi evaluates first). }
{$APPTYPE CONSOLE}

type
  TNode = class
    Name: string;
    Next: TNode;
    constructor Create(const AName: string; ANext: TNode);
  end;

  TStack = class
    FItems: TArray<Integer>;
    FTop: Integer;
    FText: string;
    FNames: TArray<string>;
    FHead: TNode;
    procedure Push(Value: Integer);
    function Grown: string;
    function Count: Integer;
    function Pairs: Integer;
    function Replaced: string;
  end;

var
  GItems: TArray<Integer>;
  GText: string;

constructor TNode.Create(const AName: string; ANext: TNode);
begin
  Name := AName;
  Next := ANext;
end;

procedure TStack.Push(Value: Integer);
begin
  if FTop = Length(FItems) then
    SetLength(FItems, FTop * 2 + 4);
  FItems[FTop] := Value;
  Inc(FTop);
end;

function TStack.Grown: string;
begin
  FText := '';
  while Length(FText) < 10 do
    FText := FText + Chr(Ord('a') + Length(FText));
  Result := FText;
end;

function TStack.Count: Integer;
var
  P: TNode;
begin
  Result := 0;
  if FHead = nil then Exit;
  P := FHead;
  while P.Next <> nil do
  begin
    Inc(Result);
    P := P.Next;
  end;
  Inc(Result);
end;

function TStack.Pairs: Integer;
var
  I, J: Integer;
begin
  Result := 0;
  for I := 0 to High(FNames) do
    for J := I + 1 to High(FNames) do
      if FNames[I] = FNames[J] then Inc(Result);
end;

function TStack.Replaced: string;
begin
  FText := Copy(FText + '!', 1, Length(FText));
  Result := FText;
end;

procedure Fill(var A: TArray<Integer>; N: Integer);
begin
  while Length(A) < N do
    SetLength(A, Length(A) + 1);
  A[High(A)] := N;
end;

var
  S: TStack;
  I, Sum: Integer;
  Old: string;
begin
  S := TStack.Create;
  Writeln('empty: ', Length(S.FItems), ' ', High(S.FItems), ' ', S.FItems = nil, ' ', S.FText = '', ' ', S.Count);
  for I := 1 to 100 do
    S.Push(I * 3);
  Sum := 0;
  for I := 0 to S.FTop - 1 do
    Inc(Sum, S.FItems[I]);
  Writeln('pushed: ', S.FTop, ' of ', Length(S.FItems), ' sum ', Sum);
  Writeln('grown: ', S.Grown, ' ', Length(S.FText), ' ', S.FText = 'abcdefghij', ' ', S.FText <> '');
  S.FNames := ['x', 'y', 'x', 'z', 'y', 'x'];
  Writeln('pairs: ', S.Pairs, ' ', Length(S.FNames), ' ', S.FNames[0] + S.FNames[3] + S.FText);
  S.FHead := TNode.Create('a', TNode.Create('b', TNode.Create('c', nil)));
  Writeln('nodes: ', S.Count, ' ', S.FHead.Next.Name, ' ', S.FHead.Next.Next.Next = nil);
  Old := S.FText;
  Writeln('replaced: ', S.FText = S.Replaced, ' ', Length(S.FText), ' ', Old <> S.FText);
  Fill(GItems, 5);
  Fill(GItems, 7);
  GText := GText + 'g';
  GText := GText + GText;
  Writeln('globals: ', Length(GItems), ' ', GItems[4], ' ', GItems[6], ' ', GText, ' ', Length(GText), ' ', GItems <> nil);
end.

(* Output:
empty: 0 -1 TRUE TRUE 0
pushed: 100 of 124 sum 15150
grown: abcdefghij 10 TRUE TRUE
pairs: 4 6 xzabcdefghij
nodes: 3 b TRUE
replaced: TRUE 10 FALSE
globals: 7 5 7 gg 2 TRUE
*)
