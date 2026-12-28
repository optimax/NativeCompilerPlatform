unit UnitQualifiedImplementationNamesUnit;
{ The unit of UnitQualifiedImplementationNames: names of its implementation part named with the unit's name in its own
  code (TO-DO-PAS "Compile VCL: The Run-Time Library's Names the VCL Uses That npas's Units Lack", Vcl.Graphics'
  GetHashCode). }

interface

type
  TRes = class
    function Hash(const Data; Count: Integer): Word;
    function OwnHash: Integer;
    function GetHashCode: Integer; override;
  end;

procedure P(I: Integer); overload;
procedure Run;

implementation

type
  TImpl = record
    X: Integer;
  end;

const
  CImpl = 42;

function GetHashCode(const Buffer; Count: Integer): Word;
var
  I: Integer;
begin
  Result := 0;
  for I := 0 to Count - 1 do
    Result := Result * 31 + PByte(NativeInt(@Buffer) + I)^;
end;

function TRes.Hash(const Data; Count: Integer): Word;
begin
  Result := UnitQualifiedImplementationNamesUnit.GetHashCode(Data, Count);
end;

function TRes.OwnHash: Integer;
begin
  Result := GetHashCode;
end;

function TRes.GetHashCode: Integer;
begin
  Result := 7;
end;

procedure P(I: Integer);
begin
  WriteLn('P int ', I);
end;

procedure P(const S: string); overload;
begin
  WriteLn('P str ', S);
end;

procedure Run;
var
  R: UnitQualifiedImplementationNamesUnit.TImpl;
begin
  R.X := UnitQualifiedImplementationNamesUnit.CImpl;
  UnitQualifiedImplementationNamesUnit.P(R.X);
  UnitQualifiedImplementationNamesUnit.P('a');
  WriteLn(SizeOf(UnitQualifiedImplementationNamesUnit.TImpl));
end;

end.
