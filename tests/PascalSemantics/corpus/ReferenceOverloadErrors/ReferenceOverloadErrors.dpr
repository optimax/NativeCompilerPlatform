program ReferenceOverloadErrors;

{ An object of a class that implements a reference to type is no argument of the type among overloads (TO-DO-PAS "Native
  Pascal: A Class Implementing a Reference-to Type Given to It"), as dcc64 37.0 chooses: of overloads of the type and
  TObject, IInterface, Pointer or another interface the class implements the other one; where the class implements no
  other one, E2250. A routine that is not overloaded takes it. }

{$APPTYPE CONSOLE}

type
  TRI = reference to function: Integer;
  IFoo = interface
    function Get: Integer;
  end;

  TBoth = class(TInterfacedObject, TRI, IFoo)
    function Invoke: Integer;
    function Get: Integer;
  end;

  TOnly = class(TInterfacedObject, TRI)
    function Invoke: Integer;
  end;

function TBoth.Invoke: Integer;
begin
  Result := 1;
end;

function TBoth.Get: Integer;
begin
  Result := 2;
end;

function TOnly.Invoke: Integer;
begin
  Result := 3;
end;

procedure A(const R: TRI); overload;
begin
end;

procedure A(const O: TObject); overload;
begin
end;

procedure B(const R: TRI); overload;
begin
end;

procedure B(const I: IInterface); overload;
begin
end;

procedure C(const R: TRI); overload;
begin
end;

procedure C(const P: Pointer); overload;
begin
end;

procedure D(const R: TRI); overload;
begin
end;

procedure D(const F: IFoo); overload;
begin
end;

procedure Alone(const R: TRI);
begin
end;

var
  Bo: TBoth;
  O: TOnly;
begin
  Bo := TBoth.Create;
  O := TOnly.Create;
  A(Bo);
  B(Bo);
  B(O);
  C(Bo);
  D(Bo);
  D(O);
  Alone(O);
end.
