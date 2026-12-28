program ListTypeArgumentErrors;
{ A bracketed list that gives a generic routine's type parameter no type, as dcc64 37.0 reports it (TO-DO-PAS "Native
  Pascal: A Type Parameter Inferred From a Bracketed List"): elements of different types given to an open array of T E2532
  (integer constants of different ranges, variables of different types, a constant beside a variable, a real beside an
  integer, a character beside a string), an empty list E2531, a list given to TArray<T> or to another generic type's array
  of T E2010 naming T and the first element's type. }

{$APPTYPE CONSOLE}

type
  TColor = (Red, Green, Blue);
  TMy<T> = array of T;

  TUtil = class
    class procedure Elem<T>(const A: array of T);
    class procedure Dyn<T>(const A: TArray<T>);
    class procedure My<T>(const A: TMy<T>);
    class procedure One<T>(const X: T);
  end;

var
  I: Integer;
  B: Byte;
  L: Int64;
  D: Double;
  S: string;
  C: Char;
  K: TColor;

class procedure TUtil.Elem<T>(const A: array of T);
begin
end;

class procedure TUtil.Dyn<T>(const A: TArray<T>);
begin
end;

class procedure TUtil.My<T>(const A: TMy<T>);
begin
end;

class procedure TUtil.One<T>(const X: T);
begin
end;

begin
  TUtil.Elem([200, 100]);
  TUtil.Elem([-5, 6]);
  TUtil.Elem([1, 300]);
  TUtil.Elem([-1, 200]);
  TUtil.Elem([1, 70000, 5000000000]);
  TUtil.Elem([I, B]);
  TUtil.Elem([B, 5]);
  TUtil.Elem([I, L]);
  TUtil.Elem([1, 2.5]);
  TUtil.Elem([D, 1]);
  TUtil.Elem(['a', 'bc']);
  TUtil.Elem([S, 'a']);
  TUtil.Elem([]);
  TUtil.Dyn([]);
  TUtil.Dyn([5, 6]);
  TUtil.Dyn([B, I]);
  TUtil.Dyn([1.5]);
  TUtil.Dyn([D]);
  TUtil.Dyn(['a', 'bc']);
  TUtil.Dyn([S]);
  TUtil.Dyn([K, Red]);
  TUtil.Dyn([5000000000]);
  TUtil.My([5, 6]);
  TUtil.My([C]);
end.
