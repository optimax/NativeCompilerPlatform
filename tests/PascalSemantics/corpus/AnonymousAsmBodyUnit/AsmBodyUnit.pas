unit AsmBodyUnit;
{ An anonymous function whose body is an asm block (AnonymousAsmBodyUnit.dpr). }

interface

implementation

uses
  System.SysUtils;

procedure P;
var
  F: TFunc<Integer>;
begin
  F := function: Integer
    asm
      mov eax, 1
    end;
end;

procedure Q;
begin
  X := 1;
end;

end.
