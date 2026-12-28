program ClassReferenceErrors;

{$APPTYPE CONSOLE}

{ What dcc64 37.0 refuses of class references (TO-DO-PAS "Native Pascal: A Class Reference of a Descendant's Class
  Reference Type"), each on dcc64's line: class of a type that no type section declares (E2003), of a record, Integer,
  an interface and a type parameter constrained to class (E2021), the record and the interface declared later in the
  section; a class reference of an ancestor, or of an unrelated class, given to a descendant's class reference type, a
  class's name too, as class of the class (E2010), in an assignment, a function's result, an argument, an open array's
  and a dynamic array's elements, a typed constant and an array constant; a class's name given to TObject (E2010); a
  descendant's class reference given to a var or an out parameter of an ancestor's class reference type, or of TClass
  (E2033); an overload none of whose class references takes it (E2250); comparisons of class references of unrelated
  classes and with a typed pointer (E2010), with an object (E2015), with an integer, an interface or a procedural value,
  or ordered (E2008); the comparisons dcc64 takes in the last statement. E2033 names the two types, as dcc64's does
  (TO-DO-PAS "Native Pascal: E2033 Naming the Two Types"). }

type
  TNeverClass = class of TNever;
  TRecClass = class of TRec;
  TIntClass = class of Integer;
  TIntfClass = class of ILater;

  ILater = interface
  end;

  TRec = record
    X: Integer;
  end;

  TBox<T: class> = class
  type
    TRef = class of T;
  end;

  TBase = class
  end;

  TChild = class(TBase)
  end;

  TOther = class
  end;

  TBaseClass = class of TBase;
  TChildClass = class of TChild;
  TOtherClass = class of TOther;

procedure TakeChild(C: TChildClass);
begin
end;

procedure TakeObject(O: TObject);
begin
end;

procedure TakeVar(var B: TBaseClass);
begin
end;

procedure TakeOut(out B: TBaseClass);
begin
  B := nil;
end;

procedure TakeVarClass(var K: TClass);
begin
end;

procedure Only(C: TChildClass); overload;
begin
end;

procedure Only(O: TOtherClass); overload;
begin
end;

procedure TakeChildren(const A: array of TChildClass);
begin
end;

function Back(B: TBaseClass): TChildClass;
begin
  Result := B;
end;

function MakeChild: TChildClass;
begin
  Result := TBase;
end;

const
  K: TChildClass = TBase;
  L: array[0..1] of TChildClass = (TChild, TBase);

var
  B: TBaseClass;
  C: TChildClass;
  U: TOtherClass;
  AnyClass: TClass;
  O: TObject;
  Child: TChild;
  P: Pointer;
  PI: PInteger;
  I: IInterface;
  N: Integer;
  F: procedure;
  D: array of TBaseClass;
begin
  C := B;
  U := C;
  C := TBase;
  C := TOther;
  TakeChild(B);
  TakeChild(TBase);
  TakeObject(TBase);
  O := TBase;
  TakeVar(C);
  TakeOut(C);
  TakeVarClass(C);
  TakeVar(B);
  Only(B);
  AnyClass := C;
  C := AnyClass;
  TakeChildren([B]);
  TakeChildren([TChild, TBase]);
  D := [C, B];
  D := [TChild, TOther];
  P := TBase;
  if U = C then Writeln('1');
  if C = TOther then Writeln('2');
  if TOther = C then Writeln('3');
  if U <> B then Writeln('4');
  if TOther = TBase then Writeln('5');
  if C = PI then Writeln('6');
  if C = Child then Writeln('7');
  if Child = C then Writeln('8');
  if Child = TBase then Writeln('9');
  if C = I then Writeln('10');
  if C = N then Writeln('11');
  if N = C then Writeln('12');
  if TChild = N then Writeln('13');
  if C = F then Writeln('14');
  if C > AnyClass then Writeln('15');
  if C < P then Writeln('16');
  if TChild > TBase then Writeln('17');
  if C >= C then Writeln('18');
  if (C = P) and (P = TChild) and (TChild = nil) and (C <> B) and (AnyClass = C) and (TObject = C) then Writeln('19');
end.
