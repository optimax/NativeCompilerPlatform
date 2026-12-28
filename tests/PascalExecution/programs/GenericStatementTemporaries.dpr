program GenericStatementTemporaries;
{ A generic routine's temporaries of its type parameter's type, a call's result that a statement discards or gives on in an
  expression, released when the statement ends, as dcc64 37.0 releases them at every argument (TO-DO-PAS "Native Pascal: A
  Discarded Result of a Type Parameter's Type Released When Its Statement Ends, as dcc64"; the Language Reference's section 16,
  item 367): through the templates at a Native Pascal interface, a variant holding one and a dynamic array of them, through the
  frontend's instances at a record holding one and in a routine that calls a TFunc<T> alone as a statement; in a block, loops
  (Continue among them), try, finally and except parts, an if's and a while's condition (released before the branch), a case's
  selector and a for loop's bound (released after the statement), a statement that raises (released before the handler),
  nested calls (the last made first) and one that leaves by Exit; a closed type's and a TArray<T>'s kept until the routine
  ends, as dcc64 keeps them. dcc64 37.0's output, at -O0 and -O2. Written for these checks. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Variants;

type
  IShape = interface
    function Name: string;
  end;

  TShape = class(TInterfacedObject, IShape)
    FName: string;
    constructor Create(const AName: string);
    destructor Destroy; override;
    function Name: string;
  end;

  TPair = record
    I: IShape;
    N: Integer;
  end;

  TShapes = array of IShape;

  TU = class
    class function Call<T>(const F: TFunc<T>): T; static;
    class function Other<T>(const A: T; const F: TFunc<T>): T; static;
    class function Two<T>(const A, B: T; const F: TFunc<T>): T; static;
    class function Arr<T>(const F: TFunc<T>): TArray<T>; static;
    class function Yes<T>(const A: T): Boolean; static;
    class procedure Discard<T>(const F: TFunc<T>); static;
    class procedure InBlocks<T>(const F: TFunc<T>); static;
    class procedure InLoops<T>(const F: TFunc<T>); static;
    class procedure InTry<T>(const F: TFunc<T>); static;
    class procedure InExpressions<T>(const F: TFunc<T>); static;
    class procedure Conditions<T>(const F: TFunc<T>); static;
    class procedure Raised<T>(const F: TFunc<T>); static;
    class procedure Nested<T>(const F: TFunc<T>); static;
    class procedure Exited<T>(const F: TFunc<T>); static;
    class procedure Alone<T>(const F: TFunc<T>); static;
    class procedure Kept<T>(const F: TFunc<T>; const G: TFunc<IShape>); static;
  end;

var
  Counter: Integer;

constructor TShape.Create(const AName: string);
begin
  FName := AName;
end;

destructor TShape.Destroy;
begin
  WriteLn('  release ', FName);
  inherited;
end;

function TShape.Name: string;
begin
  Result := FName;
end;

function Fresh: IShape;
begin
  Inc(Counter);
  Result := TShape.Create('shape' + IntToStr(Counter));
end;

function FreshVariant: Variant;
begin
  Inc(Counter);
  Result := IShape(TShape.Create('variant' + IntToStr(Counter)));
end;

function FreshPair: TPair;
begin
  Inc(Counter);
  Result.I := TShape.Create('pair' + IntToStr(Counter));
  Result.N := Counter;
end;

function FreshShapes: TShapes;
begin
  Inc(Counter);
  SetLength(Result, 1);
  Result[0] := TShape.Create('array' + IntToStr(Counter));
end;

class function TU.Call<T>(const F: TFunc<T>): T;
begin
  Result := F();
end;

class function TU.Other<T>(const A: T; const F: TFunc<T>): T;
begin
  Result := F();
end;

class function TU.Two<T>(const A, B: T; const F: TFunc<T>): T;
begin
  Result := F();
end;

class function TU.Arr<T>(const F: TFunc<T>): TArray<T>;
begin
  SetLength(Result, 1);
  Result[0] := F();
end;

class function TU.Yes<T>(const A: T): Boolean;
begin
  Result := True;
end;

class procedure TU.Discard<T>(const F: TFunc<T>);
begin
  WriteLn('  discard begins');
  Call<T>(F);
  WriteLn('  after the call');
  F();
  WriteLn('  after F()');
  WriteLn('  discard ends');
end;

class procedure TU.InBlocks<T>(const F: TFunc<T>);
begin
  begin
    Call<T>(F);
    WriteLn('  in the block');
  end;
  WriteLn('  after the block');
end;

class procedure TU.InLoops<T>(const F: TFunc<T>);
var
  I: Integer;
begin
  for I := 1 to 2 do
  begin
    Call<T>(F);
    WriteLn('  pass ', I);
  end;
  I := 0;
  while I < 2 do
  begin
    Inc(I);
    Call<T>(F);
    if I = 1 then Continue;
    WriteLn('  while ', I);
  end;
  repeat
    Call<T>(F);
    Inc(I);
  until I > 3;
  WriteLn('  after the loops');
end;

class procedure TU.InTry<T>(const F: TFunc<T>);
begin
  try
    Call<T>(F);
    WriteLn('  in the try');
  finally
    Call<T>(F);
    WriteLn('  in the finally');
  end;
  try
    Call<T>(F);
    raise Exception.Create('raised');
  except
    on E: Exception do
    begin
      Call<T>(F);
      WriteLn('  caught ', E.Message);
    end;
  end;
  WriteLn('  after the try');
end;

class procedure TU.InExpressions<T>(const F: TFunc<T>);
begin
  WriteLn('  yes ', Yes<T>(Call<T>(F)));
  WriteLn('  after the expression');
  WriteLn('  yes ', Yes<T>(F()));
  WriteLn('  after F() in an expression');
end;

class procedure TU.Conditions<T>(const F: TFunc<T>);
var
  I: Integer;
begin
  if Yes<T>(Call<T>(F)) then WriteLn('  in then');
  WriteLn('  after the if');
  I := 0;
  while (I < 1) and Yes<T>(Call<T>(F)) do
  begin
    WriteLn('  in while');
    Inc(I);
  end;
  WriteLn('  after the while');
  case Ord(Yes<T>(Call<T>(F))) of
    1: WriteLn('  in case');
  end;
  WriteLn('  after the case');
  for I := 1 to Ord(Yes<T>(Call<T>(F))) do WriteLn('  in for');
  WriteLn('  after the for');
  if Counter > 0 then Call<T>(F) else WriteLn('  not called');
  WriteLn('  after the if''s call');
end;

class procedure TU.Raised<T>(const F: TFunc<T>);
begin
  try
    WriteLn('  yes ', Yes<T>(Call<T>(F)), ' ', StrToInt('x'));
  except
    WriteLn('  caught');
  end;
  WriteLn('  after the raise');
end;

class procedure TU.Nested<T>(const F: TFunc<T>);
begin
  Other<T>(Call<T>(F), F);
  WriteLn('  after nested');
  Two<T>(Call<T>(F), Call<T>(F), F);
  WriteLn('  after two');
end;

class procedure TU.Exited<T>(const F: TFunc<T>);
begin
  Call<T>(F);
  if Assigned(F) then Exit;
  WriteLn('  not reached');
end;

class procedure TU.Alone<T>(const F: TFunc<T>);
begin
  F;
  WriteLn('  after F;');
  Call<T>(F);
  WriteLn('  after the call');
end;

class procedure TU.Kept<T>(const F: TFunc<T>; const G: TFunc<IShape>);
begin
  Arr<T>(F);
  WriteLn('  after a discarded TArray<T>');
  WriteLn('  length ', Length(Arr<T>(F)));
  WriteLn('  after a TArray<T> in an expression');
  TU.Call<IShape>(G);
  WriteLn('  after a closed instance');
  WriteLn('  name ', TU.Call<IShape>(G).Name);
  WriteLn('  after a closed instance in an expression');
end;

begin
  WriteLn('interface');
  TU.Discard<IShape>(Fresh);
  WriteLn('variant');
  TU.Discard<Variant>(FreshVariant);
  WriteLn('array');
  TU.Discard<TShapes>(FreshShapes);
  WriteLn('pair');
  TU.Discard<TPair>(FreshPair);
  WriteLn('blocks');
  TU.InBlocks<IShape>(Fresh);
  WriteLn('loops');
  TU.InLoops<IShape>(Fresh);
  WriteLn('try');
  TU.InTry<IShape>(Fresh);
  WriteLn('expressions');
  TU.InExpressions<IShape>(Fresh);
  WriteLn('expressions of a variant');
  TU.InExpressions<Variant>(FreshVariant);
  WriteLn('expressions of a pair');
  TU.InExpressions<TPair>(FreshPair);
  WriteLn('conditions');
  TU.Conditions<IShape>(Fresh);
  WriteLn('conditions of a pair');
  TU.Conditions<TPair>(FreshPair);
  WriteLn('raised');
  TU.Raised<IShape>(Fresh);
  WriteLn('nested');
  TU.Nested<IShape>(Fresh);
  WriteLn('nested pairs');
  TU.Nested<TPair>(FreshPair);
  WriteLn('exit');
  TU.Exited<IShape>(Fresh);
  WriteLn('after exit');
  WriteLn('alone');
  TU.Alone<IShape>(Fresh);
  WriteLn('kept');
  TU.Kept<IShape>(Fresh, Fresh);
  WriteLn('end');
end.

(* Output:
interface
  discard begins
  release shape1
  after the call
  release shape2
  after F()
  discard ends
variant
  discard begins
  release variant3
  after the call
  release variant4
  after F()
  discard ends
array
  discard begins
  release array5
  after the call
  release array6
  after F()
  discard ends
pair
  discard begins
  release pair7
  after the call
  release pair8
  after F()
  discard ends
blocks
  release shape9
  in the block
  after the block
loops
  release shape10
  pass 1
  release shape11
  pass 2
  release shape12
  release shape13
  while 2
  release shape14
  release shape15
  after the loops
try
  release shape16
  in the try
  release shape17
  in the finally
  release shape18
  release shape19
  caught raised
  after the try
expressions
  yes TRUE
  release shape20
  after the expression
  yes TRUE
  release shape21
  after F() in an expression
expressions of a variant
  yes TRUE
  release variant22
  after the expression
  yes TRUE
  release variant23
  after F() in an expression
expressions of a pair
  yes TRUE
  release pair24
  after the expression
  yes TRUE
  release pair25
  after F() in an expression
conditions
  release shape26
  in then
  after the if
  release shape27
  in while
  after the while
  in case
  release shape28
  after the case
  in for
  release shape29
  after the for
  release shape30
  after the if's call
conditions of a pair
  release pair31
  in then
  after the if
  release pair32
  in while
  after the while
  in case
  release pair33
  after the case
  in for
  release pair34
  after the for
  release pair35
  after the if's call
raised
  yes TRUE   release shape36
  caught
  after the raise
nested
  release shape38
  release shape37
  after nested
  release shape41
  release shape40
  release shape39
  after two
nested pairs
  release pair43
  release pair42
  after nested
  release pair46
  release pair45
  release pair44
  after two
exit
  release shape47
after exit
alone
  release shape48
  after F;
  release shape49
  after the call
kept
  after a discarded TArray<T>
  length 1
  after a TArray<T> in an expression
  after a closed instance
  name shape53
  after a closed instance in an expression
  release shape52
  release shape50
  release shape53
  release shape51
end
*)
