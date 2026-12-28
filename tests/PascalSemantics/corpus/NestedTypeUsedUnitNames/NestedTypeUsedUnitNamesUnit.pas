unit NestedTypeUsedUnitNamesUnit;

interface

type
  THook = class
    function Services: string;
    function Later: string;
    function Other: string;
  end;

function Services: string;
function Later: string;
function Other: string;

implementation

function THook.Services: string; begin Result := 'THook.Services'; end;
function THook.Later: string; begin Result := 'THook.Later'; end;
function THook.Other: string; begin Result := 'THook.Other'; end;
function Services: string; begin Result := 'Services'; end;
function Later: string; begin Result := 'Later'; end;
function Other: string; begin Result := 'Other'; end;

end.
