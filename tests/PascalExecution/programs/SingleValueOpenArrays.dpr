program SingleValueOpenArrays;

{ A single value of an open array parameter's element type given to it as an open array of one element, as dcc64 37.0
  passes it (TO-DO-PAS "Native Pascal: A Single Value Given to an Open Array Parameter"): Length 1, High 0; to a var or
  out parameter the variable itself, a field or an element too, written there, an out one cleared before the call (a
  string emptied, an interface released); to a const one a variable by its own address, a const parameter, a typed
  constant, a property that reads a field, and a function's, a method's, a property reader's, a class operator's and
  Copy's result; to a value one a copy the routine writes; an array of const's TVarRec, an open array of dynamic arrays'
  array, a generic class's array of T; overloads with an Int64, an Integer and a Byte; a variable changed by a later
  argument's call read after it. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  IFoo = interface
    ['{5C1A2B3D-4E5F-4A6B-8C7D-9E0F1A2B3C4D}']
    function N: Integer;
  end;

  TFoo = class(TInterfacedObject, IFoo)
    FN: Integer;
    constructor Create(AN: Integer);
    destructor Destroy; override;
    function N: Integer;
  end;

  TPair = record
    S: string;
    K: Integer;
    class operator Add(const A, B: TPair): TPair;
  end;

  THolder = class
    FText: string;
    function GetText: string;
    property Text: string read FText;
    property Got: string read GetText;
  end;

  TBox<T> = class
    procedure Show(const A: array of T);
    procedure Clear(var A: array of T);
  end;

procedure TBox<T>.Show(const A: array of T);
begin
  WriteLn('box ', Length(A));
end;

procedure TBox<T>.Clear(var A: array of T);
begin
  A[0] := Default(T);
end;

constructor TFoo.Create(AN: Integer);
begin
  inherited Create;
  FN := AN;
end;

destructor TFoo.Destroy;
begin
  WriteLn('destroy ', FN);
  inherited;
end;

function TFoo.N: Integer;
begin
  Result := FN;
end;

class operator TPair.Add(const A, B: TPair): TPair;
begin
  Result.S := A.S + B.S;
  Result.K := A.K + B.K;
end;

function THolder.GetText: string;
begin
  Result := FText + '*';
end;

const
  Typed: Integer = 31;

var
  Address: Pointer;

procedure VarStrings(var A: array of string);
begin
  WriteLn('var ', Length(A), ' ', High(A), ' ', Low(A), ' ', Pointer(@A[0]) = Address, ' [', A[0], ']');
  A[0] := A[0] + '!';
end;

procedure OutStrings(out A: array of string);
begin
  WriteLn('out ', Length(A), ' ', Pointer(@A[0]) = Address, ' [', A[0], ']');
  A[0] := 'written';
end;

procedure ConstStrings(const A: array of string);
var
  S: string;
begin
  for S in A do
    WriteLn('const ', Length(A), ' ', Pointer(@A[0]) = Address, ' [', S, ']');
end;

procedure ValueStrings(A: array of string);
begin
  WriteLn('value ', Length(A), ' ', Pointer(@A[0]) = Address, ' [', A[0], ']');
  A[0] := 'changed';
end;

procedure VarIntegers(var A: array of Integer);
begin
  WriteLn('var integers ', Length(A), ' ', A[0]);
  Inc(A[0]);
end;

procedure ConstIntegers(const A: array of Integer);
begin
  WriteLn('const integers ', Length(A), ' ', Pointer(@A[0]) = Address, ' ', A[0]);
end;

procedure ValueIntegers(A: array of Integer);
begin
  A[0] := A[0] * 10;
  WriteLn('value integers ', Length(A), ' ', A[0]);
end;

procedure OutFoos(out A: array of IFoo);
begin
  WriteLn('out foos ', Length(A), ' ', A[0] = nil);
  A[0] := TFoo.Create(2);
end;

procedure ConstPairs(const A: array of TPair);
begin
  WriteLn('pairs ', Length(A), ' ', Pointer(@A[0]) = Address, ' ', A[0].S, ' ', A[0].K);
end;

procedure Consts(const A: array of const);
begin
  WriteLn('consts ', Length(A), ' ', A[0].VType = vtInteger, ' ', A[0].VInteger);
end;

procedure ByteArrays(const A: array of TBytes);
begin
  WriteLn('byte arrays ', Length(A), ' ', Length(A[0]), ' ', A[0][1]);
end;

procedure Overloaded(const A: array of Integer); overload;
begin
  WriteLn('overloaded open ', Length(A));
end;

procedure Overloaded(A: Int64); overload;
begin
  WriteLn('overloaded Int64 ', A);
end;

procedure Exact(const A: array of Integer); overload;
begin
  WriteLn('exact open ', Length(A));
end;

procedure Exact(A: Integer); overload;
begin
  WriteLn('exact Integer ', A);
end;

procedure Bytes(const A: array of Byte); overload;
begin
  WriteLn('bytes open ', Length(A), ' ', A[0]);
end;

procedure Bytes(A: Integer); overload;
begin
  WriteLn('bytes Integer ', A);
end;

procedure Later(const A: array of string; N: Integer);
begin
  WriteLn('later [', A[0], '] ', N);
end;

function Twice(N: Integer): Integer;
begin
  Result := N * 2;
end;

function Made(const S: string): string;
begin
  Result := S + '?';
end;

var
  Text: string;

function Change: Integer;
begin
  Text := 'changed by the call';
  Result := 7;
end;

procedure InRoutine(const C: string; V: Integer; const Items: array of string);
begin
  Address := @C;
  ConstStrings(C);
  Address := @Items[1];
  ConstStrings(Items[1]);
  VarIntegers(V);
  WriteLn('value parameter ', V);
end;

var
  Pair: TPair;
  Strings: array[0..2] of string;
  Dynamic: TArray<string>;
  I: Integer;
  B: Byte;
  P: ^Integer;
  Foo: IFoo;
  Holder: THolder;
  Rec: TVarRec;
  Bs: TBytes;
  Box: TBox<string>;
begin
  Text := 'abc';
  Address := @Text;
  VarStrings(Text);
  WriteLn('after var ', Text);
  OutStrings(Text);
  WriteLn('after out ', Text);
  ConstStrings(Text);
  ValueStrings(Text);
  WriteLn('after value ', Text);
  Pair.S := 'pair';
  Pair.K := 5;
  Address := @Pair.S;
  VarStrings(Pair.S);
  WriteLn('after field ', Pair.S);
  Strings[1] := 'element';
  Address := @Strings[1];
  VarStrings(Strings[1]);
  WriteLn('after element ', Strings[1]);
  Dynamic := ['x', 'y'];
  Address := @Dynamic[1];
  OutStrings(Dynamic[1]);
  WriteLn('after dynamic ', Dynamic[0], ' ', Dynamic[1]);
  ConstStrings(Made(Text));
  ConstStrings(Copy(Text, 1, 3));
  Holder := THolder.Create;
  Holder.FText := 'held';
  Address := @Holder.FText;
  ConstStrings(Holder.Text);
  ConstStrings(Holder.Got);
  ConstStrings(Holder.GetText);
  Holder.Free;
  InRoutine('const', 4, Strings);
  I := 41;
  Address := @I;
  VarIntegers(I);
  WriteLn('after var integers ', I);
  ConstIntegers(I);
  ValueIntegers(I);
  WriteLn('after value integers ', I);
  ConstIntegers(Twice(I));
  P := @I;
  ConstIntegers(P^);
  ConstIntegers((I));
  Address := @Typed;
  ConstIntegers(Typed);
  Foo := TFoo.Create(1);
  WriteLn('before out foos');
  OutFoos(Foo);
  WriteLn('after out foos ', Foo.N);
  Foo := nil;
  Address := @Pair;
  ConstPairs(Pair);
  ConstPairs(Pair + Pair);
  Rec.VType := vtInteger;
  Rec.VInteger := 12;
  Consts(Rec);
  Bs := [3, 4, 5];
  ByteArrays(Bs);
  Overloaded(I);
  Exact(I);
  B := 9;
  Bytes(B);
  Box := TBox<string>.Create;
  Text := 'boxed';
  Box.Show(Text);
  Box.Clear(Text);
  WriteLn('after box [', Text, ']');
  Box.Free;
  Text := 'before';
  Later(Text, Change);
  WriteLn('done');
end.

(* Output:
var 1 0 0 TRUE [abc]
after var abc!
out 1 TRUE []
after out written
const 1 TRUE [written]
value 1 FALSE [written]
after value written
var 1 0 0 TRUE [pair]
after field pair!
var 1 0 0 TRUE [element]
after element element!
out 1 TRUE []
after dynamic x written
const 1 FALSE [written?]
const 1 FALSE [wri]
const 1 TRUE [held]
const 1 FALSE [held*]
const 1 FALSE [held*]
const 1 TRUE [const]
const 1 TRUE [element!]
var integers 1 4
value parameter 5
var integers 1 41
after var integers 42
const integers 1 TRUE 42
value integers 1 420
after value integers 42
const integers 1 FALSE 84
const integers 1 TRUE 42
const integers 1 TRUE 42
const integers 1 TRUE 31
before out foos
destroy 1
out foos 1 TRUE
after out foos 2
destroy 2
pairs 1 TRUE pair! 5
pairs 1 FALSE pair!pair! 10
consts 1 TRUE 12
byte arrays 1 3 4
overloaded open 1
exact Integer 42
bytes open 1 9
box 1
after box []
later [changed by the call] 7
done
*)
