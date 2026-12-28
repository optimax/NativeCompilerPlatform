{ What Delphi's Winapi.UIAutomation declares otherwise than Microsoft's metadata, written for Native Pascal (TO-DO-PAS
  "Compile VCL: The Other Windows Units the VCL Uses"): the object identifier of the provider's root as Delphi's unsigned
  value, which the VCL compares with a WM_GETOBJECT message's LParam. }

const
  UiaRootObjectId = $FFFFFFE7;
