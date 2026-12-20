// Copyright 2026 Wavelaps. All rights reserved.
// Proprietary and confidential: use only with a valid TrakXR licence key. See LICENSE.
mergeInto(LibraryManager.library, {
  TrakXRReport: function (json) { window.TrakXRUnity.report(JSON.parse(UTF8ToString(json))) },
  TrakXRAction: function (id) { window.TrakXRUnity.action(UTF8ToString(id)) },
});
