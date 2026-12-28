program TypeParameterOverloadErrors;
{ A value of a type parameter given to overloads that neither its class constraint nor its interfaces take is E2250, as
  dcc64 37.0 reports it in the generic's body (TO-DO-PAS "Native Pascal: A Class-Constrained Type Parameter's Value Among
  Overloads, as dcc64", its probes): an unconstrained T's, a record or a constructor one's beside a string and a TObject,
  a T: class's beside an Integer and a string; a T: class's beside a string and a TObject, and a T: IInterface's beside an
  IInterface and a TObject, taken. }
{$APPTYPE CONSOLE}
type
  TUBox<T> = class
    FValue: T;
    procedure Show;
  end;

  TRBox<T: record> = class
    FValue: T;
    procedure Show;
  end;

  TKBox<T: constructor> = class
    FValue: T;
    procedure Show;
  end;

  TCBox<T: class> = class
    FValue: T;
    procedure Show;
  end;

  TIBox<T: IInterface> = class
    FValue: T;
    procedure Show;
  end;

procedure F(const S: string); overload; begin WriteLn('F string ', S); end;
procedure F(O: TObject); overload; begin WriteLn('F TObject ', O.ClassName); end;

procedure N(I: Integer); overload; begin WriteLn('N Integer'); end;
procedure N(const S: string); overload; begin WriteLn('N string'); end;

procedure K(I: IInterface); overload; begin WriteLn('K IInterface'); end;
procedure K(O: TObject); overload; begin WriteLn('K TObject ', O.ClassName); end;

procedure TUBox<T>.Show;
begin
  F(FValue);
end;

procedure TRBox<T>.Show;
begin
  F(FValue);
end;

procedure TKBox<T>.Show;
begin
  F(FValue);
end;

procedure TCBox<T>.Show;
begin
  N(FValue);
  F(FValue);
end;

procedure TIBox<T>.Show;
begin
  K(FValue);
end;

begin
end.
