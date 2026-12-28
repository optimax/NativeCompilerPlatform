program ListFunctionElementErrors;

{$APPTYPE CONSOLE}

// A function's name or procedural value in a bracketed list given to overloads where a dynamic array is one of them is
// its call to each, as dcc64 37.0 reads it: of an open and a dynamic array of TFunc E2250, a function of a parameter
// E2035 alone; a list given to a set that is the only overload taking a list is the set's, its E2001; to a dynamic array
// of a procedural type a procedural value is its call, E2010 'TFunc' and 'Integer'.

type
  TFunc = function: Integer;
  TFunc2 = function: Integer;
  TFuncX = function(X: Integer): Integer;
  TProc = procedure;
  TByteSet = set of Byte;

function G: Integer; begin Result := 1; end;
function H(X: Integer): Integer; begin Result := X; end;

procedure TakeB(const A: array of TFunc); overload; begin end;
procedure TakeB(const A: TArray<TFunc>); overload; begin end;
procedure TakeH(const A: array of TFuncX); overload; begin end;
procedure TakeH(const A: TArray<TFuncX>); overload; begin end;
procedure TakeE(const S: TByteSet); overload; begin end;
procedure TakeE(I: Integer); overload; begin end;
procedure T7(const S: TByteSet); overload; begin end;
procedure T7(const A: array of Integer); overload; begin end;
procedure T8(const S: TByteSet); overload; begin end;
procedure T8(const S: string); overload; begin end;
procedure B3(const A: TArray<TFunc>); overload; begin end;
procedure B3(I: Integer); overload; begin end;
procedure B4(const A: TArray<TFunc>); overload; begin end;
procedure B4(const A: array of string); overload; begin end;
procedure B5(const A: array of TFunc); overload; begin end;
procedure B5(const A: TArray<TProc>); overload; begin end;
procedure B6(const A: array of TFunc); overload; begin end;
procedure B6(const A: TArray<string>); overload; begin end;
procedure B7(const A: array of TFunc); overload; begin end;
procedure B7(const A: array of TFunc2); overload; begin end;
procedure B8(const A: TArray<TFunc>); overload; begin end;
procedure B8(const A: TArray<TFunc2>); overload; begin end;
procedure TakeD(const A: TArray<TFunc>); begin end;

var
  F: TFunc;
  D: Double;
  J: Integer;
  AF: TArray<TFunc>;

begin
  F := G;
  D := 1;
  TakeB([G]);
  J := 'a';
  TakeH([H]);
  J := 'b';
  TakeE([D]);
  J := 'c';
  TakeB([F]);
  J := 'd';
  TakeB([G, F]);
  J := 'e';
  T7([D]);
  T8([D]);
  B3([G]);
  B4([G]);
  B5([G]);
  B6([G]);
  B7([G]);
  B8([G]);
  B3([F]);
  B4([F]);
  B8([F]);
  TakeD([F]);
  AF := [F];
  J := 'f';
end.
