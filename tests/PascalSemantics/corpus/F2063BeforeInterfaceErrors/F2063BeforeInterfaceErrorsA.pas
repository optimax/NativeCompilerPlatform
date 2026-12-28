unit F2063BeforeInterfaceErrorsA;

{ The first unit of F2063BeforeInterfaceErrors, with errors after its uses clause. }

interface

uses
  F2063BeforeInterfaceErrorsB;

const
  CI = MissingI;

implementation

procedure Q;
begin
  WriteLn(MissingM);
end;

end.
