unit DispinterfaceUnit;

// The dispinterface DispinterfacePlatform names from another unit (TO-DO-PAS "Native Pascal: E2229 for a Dispinterface
// Without Its GUID").

interface

type
  IUD = dispinterface
    ['{10000000-0000-0000-C000-000000000046}']
    procedure M; dispid 1;
  end;

implementation

end.
