program NativeIntSignatureErrors;

{$APPTYPE CONSOLE}

{ Signatures that dcc64 37.0 takes as one where they differ only by NativeInt and Int64 (NativeUInt and UInt64; TO-DO-PAS
  "Native Pascal: NativeInt as Int64 in Signatures", its probes), no error: an implementation after forward, a class's
  method's, an override, an interface's method implemented, a property's reader and writer, a routine given to a
  procedural type, a method pointer and a reference to type (which npas refuses as NP0001 when it lowers them). Each error
  on dcc64's line: a type declared type NativeInt, and PNativeInt beside PInt64, are types of their own: E2037 for a
  method's implementation, E2065 for the declaration it leaves unimplemented, E2291 for an interface's method, E2010 for a
  procedural value. }

type
  TN = type NativeInt;
  TProc64 = procedure(X: Int64);
  TMeth64 = procedure(X: Int64) of object;
  TRef64 = reference to procedure(X: Int64);

  IFoo = interface
    procedure Go(X: Int64);
    procedure Run(P: PInt64);
  end;

  TBase = class
    procedure V(X: Int64); virtual;
  end;

  TFoo = class(TInterfacedObject, IFoo)
  private
    function GetValue: NativeInt;
  public
    procedure Go(X: NativeInt);
    procedure Run(P: PNativeInt);
    procedure M(X: Int64);
    procedure N(X: Int64);
    procedure E(X: NativeInt);
    property Value: Int64 read GetValue;
  end;

  TDerived = class(TBase)
    procedure V(X: NativeInt); override;
  end;

procedure A(X: Int64); forward;

procedure A(X: NativeInt);
begin
end;

procedure TBase.V(X: Int64);
begin
end;

procedure TDerived.V(X: NativeInt);
begin
end;

function TFoo.GetValue: NativeInt;
begin
  Result := 0;
end;

procedure TFoo.Go(X: NativeInt);
begin
end;

procedure TFoo.Run(P: PNativeInt);
begin
end;

procedure TFoo.M(X: NativeInt);
begin
end;

procedure TFoo.N(X: TN);
begin
end;

procedure TFoo.E(X: NativeInt);
begin
end;

procedure Plain(X: NativeInt);
begin
end;

procedure Distinct(X: TN);
begin
end;

var
  P: TProc64;
  MP: TMeth64;
  R: TRef64;
  F: TFoo;
begin
  F := TFoo.Create;
  P := Plain;
  MP := F.E;
  R := Plain;
  P := Distinct;
  R := Distinct;
end.
