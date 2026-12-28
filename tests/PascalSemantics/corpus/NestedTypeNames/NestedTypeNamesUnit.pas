unit NestedTypeNamesUnit;

{ The types and variables another unit declares, which NestedTypeNames names in E2010. }

interface

uses
  System.Classes, NestedTypeNames.Second;

type
  TURec = record X: Integer; end;
  TUK = class end;
  TUC = class
  type
    TUN = record
      X: Integer;
      F: record A: Integer; end;
    end;
  end;

var
  UObj: array of TObject;
  UList: array of TList;
  URecs: array of TURec;
  UVRecs: array of TVRec;
  UNested: array of TUC.TUN;

implementation

end.
