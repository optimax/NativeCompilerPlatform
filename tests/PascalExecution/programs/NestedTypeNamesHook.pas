unit NestedTypeNamesHook;
{ The unit of NestedTypeNames: a class whose instance method has the name of a routine of the unit, as Vcl.Themes'
  StyleServices and TStyleHook's (TO-DO-PAS "Compile VCL: The VCL's Errors in npas's Binding"), and names that the
  program's nested type's enclosing type declares too. }

interface

type
  THook = class
    function Services: string; virtual;
    class function ClassServices: string;
  end;

const
  UK = 'NestedTypeNamesHook.UK';

function Services(X: Integer = 0): string;
function ClassServices: string;
function UF: string;

implementation

function THook.Services: string;
begin
  Result := 'THook.Services';
end;

class function THook.ClassServices: string;
begin
  Result := 'THook.ClassServices';
end;

function Services(X: Integer): string;
begin
  Result := 'NestedTypeNamesHook.Services ' + Chr(Ord('0') + X);
end;

function ClassServices: string;
begin
  Result := 'NestedTypeNamesHook.ClassServices';
end;

function UF: string;
begin
  Result := 'NestedTypeNamesHook.UF';
end;

end.
