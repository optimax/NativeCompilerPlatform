program SingleOpenValueErrors;

{ A single value an open array parameter does not take as an array of one element, refused as dcc64 37.0 refuses it
  (TO-DO-PAS "Native Pascal: A Single Value Given to an Open Array Parameter"): a constant E2192, of any type, to an
  array of const too; a value neither of the element type nor an array of it E2010, a var parameter's too, the types
  named as dcc64 names them; of the element type, to a var or out parameter a call's result E2036 and another value
  that is no variable E2197; to a const or value one a value that is no variable or call's result E2036 where dcc64
  holds it in memory (a string, a variant, a set of more than 8 bytes) or Chr or Sqr of an integer makes it, E2010 for
  another. }

{$APPTYPE CONSOLE}

type
  TDistinct = type Integer;
  TSet = set of 0..100;

  THolder = class
    FText: string;
    property Text: string read FText;
  end;

const
  K = 5;
  Typed: Integer = 6;

procedure VarStrings(var A: array of string);
begin
end;

procedure OutStrings(out A: array of string);
begin
end;

procedure ConstStrings(const A: array of string);
begin
end;

procedure ValueStrings(A: array of string);
begin
end;

procedure VarIntegers(var A: array of Integer);
begin
end;

procedure ConstIntegers(const A: array of Integer);
begin
end;

procedure ConstObjects(const A: array of TObject);
begin
end;

procedure ConstPointers(const A: array of Pointer);
begin
end;

procedure ConstChars(const A: array of Char);
begin
end;

procedure ConstVariants(const A: array of Variant);
begin
end;

procedure ConstSets(const A: array of TSet);
begin
end;

procedure VarArrays(var A: array of TArray<Integer>);
begin
end;

procedure Consts(const A: array of const);
begin
end;

function Made(const S: string): string;
begin
  Result := S;
end;

function GetArray: TArray<Integer>;
begin
  Result := nil;
end;

procedure InConst(const C: string);
begin
  VarStrings(C);
end;

var
  S: string;
  I: Integer;
  B: Byte;
  Ch: Char;
  V: Variant;
  St: TSet;
  Distinct: TDistinct;
  Holder: THolder;
begin
  VarStrings('x');
  OutStrings('x');
  VarStrings(Made(S));
  VarArrays(GetArray);
  VarStrings(S + S);
  VarIntegers(Typed);
  VarStrings(Holder.Text);
  VarIntegers(B);
  VarIntegers(Made(S));
  ConstStrings('x');
  ConstIntegers(K);
  ConstIntegers(K + 1);
  Consts(5);
  ConstPointers(nil);
  ConstStrings(S + S);
  ValueStrings(S + S);
  ConstStrings(Concat(S, S));
  ConstStrings(string(Ch));
  ConstVariants(V + V);
  ConstSets(St + St);
  ConstIntegers(Sqr(I));
  ConstChars(Chr(I));
  ConstIntegers(I * 2);
  ConstIntegers(Length(S));
  ConstIntegers(Abs(I));
  ConstIntegers(B);
  ConstIntegers(Distinct);
  ConstObjects(Holder);
  Consts(I);
  ConstChars(S);
end.
