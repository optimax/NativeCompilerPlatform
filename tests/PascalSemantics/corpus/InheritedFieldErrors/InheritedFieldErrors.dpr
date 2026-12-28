program InheritedFieldErrors;

{ A field named through its type or by inherited, and an object type's method named through its type as a value, as dcc64
  37.0 reports them (TO-DO-PAS "Native Pascal: Method Pointers of an Object's Methods"): TObj.X of an object type's field
  E2096 in its own methods, a descendant's and outside them, SizeOf(TObj.X) too; inherited X of a field E2096 in any
  method, an object type's, a class's instance method and a class var's; a class var in a static class method of an object
  type E2124; TObj.M as a method pointer E2010 'Procedure', in a method of the type too; TObj.M called outside its methods
  E2075. inherited P of a property is read. }

{$APPTYPE CONSOLE}

type
  TProc0 = procedure of object;

  TBase = object
    X: Integer;
    procedure M;
    procedure N;
    class procedure CM; static;
  end;

  TDer = object(TBase)
    procedure K;
  end;

  TA = class
    X: Integer;
    class var CV: Integer;
    function GetP: Integer;
    property P: Integer read GetP;
  end;

  TB = class(TA)
    procedure M;
  end;

procedure TBase.M;
begin
  TBase.X := 5;
  Writeln(TBase.X);
end;

procedure TBase.N;
var
  P: TProc0;
begin
  P := TBase.M;
  P;
end;

class procedure TBase.CM;
begin
  X := 1;
end;

procedure TDer.K;
begin
  TBase.X := 7;
  inherited X := 8;
  Writeln(inherited X);
end;

function TA.GetP: Integer;
begin
  Result := 1;
end;

procedure TB.M;
begin
  inherited X := 8;
  Writeln(inherited CV);
  Writeln(inherited P);
end;

var
  P: TProc0;
  I: Integer;
begin
  TBase.X := 1;
  I := TBase.X;
  I := SizeOf(TBase.X);
  P := TBase.M;
  TBase.M;
  Writeln(I);
end.
