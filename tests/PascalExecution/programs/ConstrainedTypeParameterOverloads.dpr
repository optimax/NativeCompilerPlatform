program ConstrainedTypeParameterOverloads;

// In a generic's body, a value of a type parameter given to overloads is ranked as a value of its class constraint
// (TObject's for class), else of its interfaces after any class's, as dcc64 37.0 chooses (TO-DO-PAS "Native Pascal: A
// Class-Constrained Type Parameter's Value Among Overloads, as dcc64", its probes): FValue: T of a TCBox<T: class> takes
// the TObject's of overloads of a string, a TPersistent, a Pointer, a Variant or an IInterface beside a TObject, whatever
// the instance's type argument (TCBox<TStringList> too); of a TPBox<T: TPersistent> the TPersistent's; of a T: IInterface
// the IInterface's; of a T: class, IInterface the TObject's beside a TObject, the IInterface's beside a string. Self of the
// generic class takes the TObject's. dcc64 37.0 prints the same, built with {$O-} and {$O+}.

{$APPTYPE CONSOLE}

uses System.SysUtils, System.Classes;

type
  TThing = class(TInterfacedObject)
    function ToString: string; override;
  end;

  TCBox<T: class> = class
    FValue: T;
    procedure Show;
    procedure ShowSelf;
  end;

  TCBox2<T: class, constructor> = class
    FValue: T;
    procedure Show;
  end;

  TPBox<T: TPersistent> = class
    FValue: T;
    procedure Show;
  end;

  TIBox<T: IInterface> = class
    FValue: T;
    procedure Show;
  end;

  TCIBox<T: class, IInterface> = class
    FValue: T;
    procedure Show;
  end;

  TPIBox<T: TInterfacedObject, IInterface> = class
    FValue: T;
    procedure Show;
  end;

function TThing.ToString: string; begin Result := 'thing'; end;

procedure F(const S: string); overload; begin WriteLn('F string ', S); end;
procedure F(O: TObject); overload; begin WriteLn('F TObject ', O.ClassName); end;

procedure G(const S: string); overload; begin WriteLn('G string ', S); end;
procedure G(O: TPersistent); overload; begin WriteLn('G TPersistent ', O.ClassName); end;
procedure G(O: TObject); overload; begin WriteLn('G TObject ', O.ClassName); end;

procedure H(P: Pointer); overload; begin WriteLn('H Pointer'); end;
procedure H(O: TObject); overload; begin WriteLn('H TObject ', O.ClassName); end;

procedure J(const V: Variant); overload; begin WriteLn('J Variant'); end;
procedure J(O: TObject); overload; begin WriteLn('J TObject ', O.ClassName); end;

procedure K(I: IInterface); overload; begin WriteLn('K IInterface'); end;
procedure K(O: TObject); overload; begin WriteLn('K TObject ', O.ClassName); end;

procedure M(const S: string); overload; begin WriteLn('M string'); end;
procedure M(I: IInterface); overload; begin WriteLn('M IInterface'); end;

procedure TCBox<T>.Show;
begin
  F(FValue);
  G(FValue);
  H(FValue);
  J(FValue);
  K(FValue);
end;

procedure TCBox<T>.ShowSelf;
begin
  F(Self);
end;

procedure TCBox2<T>.Show;
begin
  F(FValue);
end;

procedure TPBox<T>.Show;
begin
  F(FValue);
  G(FValue);
end;

procedure TIBox<T>.Show;
begin
  K(FValue);
  M(FValue);
end;

procedure TCIBox<T>.Show;
begin
  K(FValue);
  M(FValue);
end;

procedure TPIBox<T>.Show;
begin
  K(FValue);
  M(FValue);
end;

var
  B: TCBox<TThing>;
  B2: TCBox2<TThing>;
  BS: TCBox<TStringList>;
  P: TPBox<TStringList>;
  BI: TIBox<IInterface>;
  BC: TCIBox<TThing>;
  BP: TPIBox<TThing>;
  O: TThing;
  I: IInterface;
begin
  O := TThing.Create;
  I := O;
  B := TCBox<TThing>.Create;
  B.FValue := O;
  B.Show;
  B.ShowSelf;
  B2 := TCBox2<TThing>.Create;
  B2.FValue := O;
  B2.Show;
  BS := TCBox<TStringList>.Create;
  BS.FValue := TStringList.Create;
  BS.Show;
  P := TPBox<TStringList>.Create;
  P.FValue := BS.FValue;
  P.Show;
  BI := TIBox<IInterface>.Create;
  BI.FValue := I;
  BI.Show;
  BC := TCIBox<TThing>.Create;
  BC.FValue := O;
  BC.Show;
  BP := TPIBox<TThing>.Create;
  BP.FValue := O;
  BP.Show;
  BS.FValue.Free;
  B.Free;
  B2.Free;
  BS.Free;
  P.Free;
  BI.Free;
  BC.Free;
  BP.Free;
end.

(* Output:
F TObject TThing
G TObject TThing
H TObject TThing
J TObject TThing
K TObject TThing
F TObject TCBox<ConstrainedTypeParameterOverloads.TThing>
F TObject TThing
F TObject TStringList
G TObject TStringList
H TObject TStringList
J TObject TStringList
K TObject TStringList
F TObject TStringList
G TPersistent TStringList
K IInterface
M IInterface
K TObject TThing
M IInterface
K TObject TThing
M IInterface
*)
