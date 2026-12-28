program ProceduralCalls;
{ A function's procedural value named in an expression without parentheses is called, as Delphi calls it (TO-DO-PAS "Native
  Pascal: Parameterless Procedural Variables in Expressions"): a procedural variable, a method pointer and a method
  reference, in Write, arithmetic, conditions, assignments, arguments, a string's concatenation, an index, a member's access,
  case, for and an array of const; and kept as a value where the context takes one: another procedural variable, Assigned,
  @, a comparison of two procedural values, a parameter of its type. }
uses
  System.SysUtils;

type
  TCount = function: Integer;
  TReady = function: Boolean of object;
  TNamer = reference to function: string;
  TItems = function: TArray<Integer>;
  TNext = function: Integer of object;
  TCountRef = reference to function: Integer;

  TCounter = class
    N: Integer;
    function Ready: Boolean;
    function Next: Integer;
  end;

  TMaker = function: TCounter;

var
  Calls: Integer;
  Shared: TCounter;

function Three: Integer;
begin
  Inc(Calls);
  Result := 3;
end;

function Four: Integer;
begin
  Result := 4;
end;

function TCounter.Ready: Boolean;
begin
  Inc(Calls);
  Result := N > 0;
end;

function TCounter.Next: Integer;
begin
  Inc(N);
  Result := N;
end;

function Items: TArray<Integer>;
begin
  Result := [10, 20, 30];
end;

function MakeCounter: TCounter;
begin
  Result := Shared;
end;

procedure Show(Value: Integer);
begin
  WriteLn('shown ', Value);
end;

procedure ShowText(const S: string);
begin
  WriteLn('text ', S);
end;

procedure Keep(F: TCount);
begin
  WriteLn('kept ', F);
end;

var
  Count, Other: TCount;
  IsReady: TReady;
  Name: TNamer;
  List: TItems;
  Maker: TMaker;
  NextOf: TNext;
  CountRef: TCountRef;
  Counter: TCounter;
  X, I: Integer;
  S: string;
  B: Boolean;
begin
  Count := Three;
  Counter := TCounter.Create;
  Shared := Counter;
  IsReady := Counter.Ready;
  Name := function: string begin Result := 'named'; end;
  List := Items;
  Maker := MakeCounter;

  WriteLn(Count);
  X := Count + 1;
  WriteLn(X);
  X := Count;
  WriteLn(X, ' ', Count * Count, ' ', -Count);
  Show(Count);
  if IsReady then WriteLn('ready') else WriteLn('not ready');
  Counter.Next;
  B := IsReady;
  if IsReady and B then WriteLn('ready') else WriteLn('not ready');
  WriteLn(Name);
  S := Name + '!';
  WriteLn(S);
  ShowText(Name);
  WriteLn(List[1], ' ', Maker.N);
  case Count of
    3: WriteLn('case three');
  else
    WriteLn('case other');
  end;
  for I := 1 to Count do Write(I, ' ');
  WriteLn;
  WriteLn(Format('%d and %s', [Count, Name]));
  WriteLn(IntToStr(Count));
  NextOf := Counter.Next;
  WriteLn(NextOf + NextOf * 10, ' ', IntToStr(NextOf));
  CountRef := function: Integer begin Result := Three + 1; end;
  case CountRef of
    4: WriteLn('ref four');
  end;
  for I := CountRef downto 3 do Write(I, ' ');
  WriteLn;
  WriteLn(List[CountRef - 2]);

  Other := Count;
  WriteLn(Assigned(Other), ' ', @Other = @Count);
  Keep(Count);
  Other := Four;
  WriteLn(Count = Other, ' ', Count < Other, ' ', @Count = @Other);
  Other := nil;
  WriteLn(Assigned(Other));
  WriteLn('calls ', Calls);
  Counter.Free;
end.

(* Output:
3
4
3 9 -3
shown 3
not ready
ready
named
named!
text named
20 1
case three
1 2 3 
3 and named
3
32 4
ref four
4 3 
30
TRUE TRUE
kept 3
FALSE TRUE FALSE
FALSE
calls 20
*)
