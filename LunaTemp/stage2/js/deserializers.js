var Deserializers = {}
Deserializers["UnityEngine.JointSpring"] = function (request, data, root) {
  var i1320 = root || request.c( 'UnityEngine.JointSpring' )
  var i1321 = data
  i1320.spring = i1321[0]
  i1320.damper = i1321[1]
  i1320.targetPosition = i1321[2]
  return i1320
}

Deserializers["UnityEngine.JointMotor"] = function (request, data, root) {
  var i1322 = root || request.c( 'UnityEngine.JointMotor' )
  var i1323 = data
  i1322.m_TargetVelocity = i1323[0]
  i1322.m_Force = i1323[1]
  i1322.m_FreeSpin = i1323[2]
  return i1322
}

Deserializers["UnityEngine.JointLimits"] = function (request, data, root) {
  var i1324 = root || request.c( 'UnityEngine.JointLimits' )
  var i1325 = data
  i1324.m_Min = i1325[0]
  i1324.m_Max = i1325[1]
  i1324.m_Bounciness = i1325[2]
  i1324.m_BounceMinVelocity = i1325[3]
  i1324.m_ContactDistance = i1325[4]
  i1324.minBounce = i1325[5]
  i1324.maxBounce = i1325[6]
  return i1324
}

Deserializers["UnityEngine.JointDrive"] = function (request, data, root) {
  var i1326 = root || request.c( 'UnityEngine.JointDrive' )
  var i1327 = data
  i1326.m_PositionSpring = i1327[0]
  i1326.m_PositionDamper = i1327[1]
  i1326.m_MaximumForce = i1327[2]
  i1326.m_UseAcceleration = i1327[3]
  return i1326
}

Deserializers["UnityEngine.SoftJointLimitSpring"] = function (request, data, root) {
  var i1328 = root || request.c( 'UnityEngine.SoftJointLimitSpring' )
  var i1329 = data
  i1328.m_Spring = i1329[0]
  i1328.m_Damper = i1329[1]
  return i1328
}

Deserializers["UnityEngine.SoftJointLimit"] = function (request, data, root) {
  var i1330 = root || request.c( 'UnityEngine.SoftJointLimit' )
  var i1331 = data
  i1330.m_Limit = i1331[0]
  i1330.m_Bounciness = i1331[1]
  i1330.m_ContactDistance = i1331[2]
  return i1330
}

Deserializers["UnityEngine.WheelFrictionCurve"] = function (request, data, root) {
  var i1332 = root || request.c( 'UnityEngine.WheelFrictionCurve' )
  var i1333 = data
  i1332.m_ExtremumSlip = i1333[0]
  i1332.m_ExtremumValue = i1333[1]
  i1332.m_AsymptoteSlip = i1333[2]
  i1332.m_AsymptoteValue = i1333[3]
  i1332.m_Stiffness = i1333[4]
  return i1332
}

Deserializers["UnityEngine.JointAngleLimits2D"] = function (request, data, root) {
  var i1334 = root || request.c( 'UnityEngine.JointAngleLimits2D' )
  var i1335 = data
  i1334.m_LowerAngle = i1335[0]
  i1334.m_UpperAngle = i1335[1]
  return i1334
}

Deserializers["UnityEngine.JointMotor2D"] = function (request, data, root) {
  var i1336 = root || request.c( 'UnityEngine.JointMotor2D' )
  var i1337 = data
  i1336.m_MotorSpeed = i1337[0]
  i1336.m_MaximumMotorTorque = i1337[1]
  return i1336
}

Deserializers["UnityEngine.JointSuspension2D"] = function (request, data, root) {
  var i1338 = root || request.c( 'UnityEngine.JointSuspension2D' )
  var i1339 = data
  i1338.m_DampingRatio = i1339[0]
  i1338.m_Frequency = i1339[1]
  i1338.m_Angle = i1339[2]
  return i1338
}

Deserializers["UnityEngine.JointTranslationLimits2D"] = function (request, data, root) {
  var i1340 = root || request.c( 'UnityEngine.JointTranslationLimits2D' )
  var i1341 = data
  i1340.m_LowerTranslation = i1341[0]
  i1340.m_UpperTranslation = i1341[1]
  return i1340
}

Deserializers["Luna.Unity.DTO.UnityEngine.Textures.Texture2D"] = function (request, data, root) {
  var i1342 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Textures.Texture2D' )
  var i1343 = data
  i1342.name = i1343[0]
  i1342.width = i1343[1]
  i1342.height = i1343[2]
  i1342.mipmapCount = i1343[3]
  i1342.anisoLevel = i1343[4]
  i1342.filterMode = i1343[5]
  i1342.hdr = !!i1343[6]
  i1342.format = i1343[7]
  i1342.wrapMode = i1343[8]
  i1342.alphaIsTransparency = !!i1343[9]
  i1342.alphaSource = i1343[10]
  i1342.graphicsFormat = i1343[11]
  i1342.sRGBTexture = !!i1343[12]
  i1342.desiredColorSpace = i1343[13]
  i1342.wrapU = i1343[14]
  i1342.wrapV = i1343[15]
  return i1342
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.Material"] = function (request, data, root) {
  var i1344 = root || new pc.UnityMaterial()
  var i1345 = data
  i1344.name = i1345[0]
  request.r(i1345[1], i1345[2], 0, i1344, 'shader')
  i1344.renderQueue = i1345[3]
  i1344.enableInstancing = !!i1345[4]
  var i1347 = i1345[5]
  var i1346 = []
  for(var i = 0; i < i1347.length; i += 1) {
    i1346.push( request.d('Luna.Unity.DTO.UnityEngine.Assets.Material+FloatParameter', i1347[i + 0]) );
  }
  i1344.floatParameters = i1346
  var i1349 = i1345[6]
  var i1348 = []
  for(var i = 0; i < i1349.length; i += 1) {
    i1348.push( request.d('Luna.Unity.DTO.UnityEngine.Assets.Material+ColorParameter', i1349[i + 0]) );
  }
  i1344.colorParameters = i1348
  var i1351 = i1345[7]
  var i1350 = []
  for(var i = 0; i < i1351.length; i += 1) {
    i1350.push( request.d('Luna.Unity.DTO.UnityEngine.Assets.Material+VectorParameter', i1351[i + 0]) );
  }
  i1344.vectorParameters = i1350
  var i1353 = i1345[8]
  var i1352 = []
  for(var i = 0; i < i1353.length; i += 1) {
    i1352.push( request.d('Luna.Unity.DTO.UnityEngine.Assets.Material+TextureParameter', i1353[i + 0]) );
  }
  i1344.textureParameters = i1352
  var i1355 = i1345[9]
  var i1354 = []
  for(var i = 0; i < i1355.length; i += 1) {
    i1354.push( request.d('Luna.Unity.DTO.UnityEngine.Assets.Material+MaterialFlag', i1355[i + 0]) );
  }
  i1344.materialFlags = i1354
  return i1344
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.Material+FloatParameter"] = function (request, data, root) {
  var i1358 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Assets.Material+FloatParameter' )
  var i1359 = data
  i1358.name = i1359[0]
  i1358.value = i1359[1]
  return i1358
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.Material+ColorParameter"] = function (request, data, root) {
  var i1362 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Assets.Material+ColorParameter' )
  var i1363 = data
  i1362.name = i1363[0]
  i1362.value = new pc.Color(i1363[1], i1363[2], i1363[3], i1363[4])
  return i1362
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.Material+VectorParameter"] = function (request, data, root) {
  var i1366 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Assets.Material+VectorParameter' )
  var i1367 = data
  i1366.name = i1367[0]
  i1366.value = new pc.Vec4( i1367[1], i1367[2], i1367[3], i1367[4] )
  return i1366
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.Material+TextureParameter"] = function (request, data, root) {
  var i1370 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Assets.Material+TextureParameter' )
  var i1371 = data
  i1370.name = i1371[0]
  request.r(i1371[1], i1371[2], 0, i1370, 'value')
  return i1370
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.Material+MaterialFlag"] = function (request, data, root) {
  var i1374 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Assets.Material+MaterialFlag' )
  var i1375 = data
  i1374.name = i1375[0]
  i1374.enabled = !!i1375[1]
  return i1374
}

Deserializers["Luna.Unity.DTO.UnityEngine.Scene.Scene"] = function (request, data, root) {
  var i1376 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Scene.Scene' )
  var i1377 = data
  i1376.name = i1377[0]
  i1376.index = i1377[1]
  i1376.startup = !!i1377[2]
  return i1376
}

Deserializers["Luna.Unity.DTO.UnityEngine.Components.Camera"] = function (request, data, root) {
  var i1378 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Components.Camera' )
  var i1379 = data
  i1378.aspect = i1379[0]
  i1378.orthographic = !!i1379[1]
  i1378.orthographicSize = i1379[2]
  i1378.backgroundColor = new pc.Color(i1379[3], i1379[4], i1379[5], i1379[6])
  i1378.nearClipPlane = i1379[7]
  i1378.farClipPlane = i1379[8]
  i1378.fieldOfView = i1379[9]
  i1378.depth = i1379[10]
  i1378.clearFlags = i1379[11]
  i1378.cullingMask = i1379[12]
  i1378.rect = i1379[13]
  request.r(i1379[14], i1379[15], 0, i1378, 'targetTexture')
  i1378.usePhysicalProperties = !!i1379[16]
  i1378.focalLength = i1379[17]
  i1378.sensorSize = new pc.Vec2( i1379[18], i1379[19] )
  i1378.lensShift = new pc.Vec2( i1379[20], i1379[21] )
  i1378.gateFit = i1379[22]
  i1378.commandBufferCount = i1379[23]
  i1378.cameraType = i1379[24]
  i1378.enabled = !!i1379[25]
  return i1378
}

Deserializers["Luna.Unity.DTO.UnityEngine.Scene.GameObject"] = function (request, data, root) {
  var i1380 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Scene.GameObject' )
  var i1381 = data
  i1380.name = i1381[0]
  i1380.tagId = i1381[1]
  i1380.enabled = !!i1381[2]
  i1380.isStatic = !!i1381[3]
  i1380.layer = i1381[4]
  return i1380
}

Deserializers["ChristmasBlockBlast.GameFlowController"] = function (request, data, root) {
  var i1382 = root || request.c( 'ChristmasBlockBlast.GameFlowController' )
  var i1383 = data
  request.r(i1383[0], i1383[1], 0, i1382, 'Config')
  request.r(i1383[2], i1383[3], 0, i1382, 'Art')
  i1382.FirstTargetCountOverride = i1383[4]
  i1382.SecondTargetCountOverride = i1383[5]
  i1382.AnalyticsDebugLog = !!i1383[6]
  return i1382
}

Deserializers["ChristmasBlockBlast.GameUIController"] = function (request, data, root) {
  var i1384 = root || request.c( 'ChristmasBlockBlast.GameUIController' )
  var i1385 = data
  request.r(i1385[0], i1385[1], 0, i1384, 'sceneRoot')
  request.r(i1385[2], i1385[3], 0, i1384, 'boardRoot')
  var i1387 = i1385[4]
  var i1386 = []
  for(var i = 0; i < i1387.length; i += 2) {
  request.r(i1387[i + 0], i1387[i + 1], 2, i1386, '')
  }
  i1384.slots = i1386
  request.r(i1385[5], i1385[6], 0, i1384, 'background')
  request.r(i1385[7], i1385[8], 0, i1384, 'cat')
  request.r(i1385[9], i1385[10], 0, i1384, 'warehouse')
  request.r(i1385[11], i1385[12], 0, i1384, 'targets')
  request.r(i1385[13], i1385[14], 0, i1384, 'tray')
  request.r(i1385[15], i1385[16], 0, i1384, 'overlay')
  request.r(i1385[17], i1385[18], 0, i1384, 'panel')
  request.r(i1385[19], i1385[20], 0, i1384, 'hand')
  request.r(i1385[21], i1385[22], 0, i1384, 'clock')
  request.r(i1385[23], i1385[24], 0, i1384, 'chatbox')
  request.r(i1385[25], i1385[26], 0, i1384, 'installRoot')
  request.r(i1385[27], i1385[28], 0, i1384, 'installIcon')
  request.r(i1385[29], i1385[30], 0, i1384, 'transients')
  request.r(i1385[31], i1385[32], 0, i1384, 'clockHand')
  request.r(i1385[33], i1385[34], 0, i1384, 'title')
  request.r(i1385[35], i1385[36], 0, i1384, 'hint')
  request.r(i1385[37], i1385[38], 0, i1384, 'scoreRoot')
  request.r(i1385[39], i1385[40], 0, i1384, 'scoreDigits')
  request.r(i1385[41], i1385[42], 0, i1384, 'bestRoot')
  request.r(i1385[43], i1385[44], 0, i1384, 'installLayer')
  request.r(i1385[45], i1385[46], 0, i1384, 'clearHint')
  request.r(i1385[47], i1385[48], 0, i1384, 'guideOutline')
  request.r(i1385[49], i1385[50], 0, i1384, 'successLogo')
  request.r(i1385[51], i1385[52], 0, i1384, 'failureLogo')
  request.r(i1385[53], i1385[54], 0, i1384, 'retry')
  request.r(i1385[55], i1385[56], 0, i1384, 'font')
  return i1384
}

Deserializers["ChristmasBlockBlast.AudioController"] = function (request, data, root) {
  var i1390 = root || request.c( 'ChristmasBlockBlast.AudioController' )
  var i1391 = data
  request.r(i1391[0], i1391[1], 0, i1390, 'Art')
  return i1390
}

Deserializers["ChristmasBlockBlast.VFXController"] = function (request, data, root) {
  var i1392 = root || request.c( 'ChristmasBlockBlast.VFXController' )
  var i1393 = data
  request.r(i1393[0], i1393[1], 0, i1392, 'Art')
  return i1392
}

Deserializers["ChristmasBlockBlast.SnowController"] = function (request, data, root) {
  var i1394 = root || request.c( 'ChristmasBlockBlast.SnowController' )
  var i1395 = data
  return i1394
}

Deserializers["ChristmasBlockBlast.ResponsiveLayoutController"] = function (request, data, root) {
  var i1396 = root || request.c( 'ChristmasBlockBlast.ResponsiveLayoutController' )
  var i1397 = data
  request.r(i1397[0], i1397[1], 0, i1396, 'View')
  return i1396
}

Deserializers["Luna.Unity.DTO.UnityEngine.Components.RectTransform"] = function (request, data, root) {
  var i1398 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Components.RectTransform' )
  var i1399 = data
  i1398.pivot = new pc.Vec2( i1399[0], i1399[1] )
  i1398.anchorMin = new pc.Vec2( i1399[2], i1399[3] )
  i1398.anchorMax = new pc.Vec2( i1399[4], i1399[5] )
  i1398.sizeDelta = new pc.Vec2( i1399[6], i1399[7] )
  i1398.anchoredPosition3D = new pc.Vec3( i1399[8], i1399[9], i1399[10] )
  i1398.rotation = new pc.Quat(i1399[11], i1399[12], i1399[13], i1399[14])
  i1398.scale = new pc.Vec3( i1399[15], i1399[16], i1399[17] )
  return i1398
}

Deserializers["Luna.Unity.DTO.UnityEngine.Components.Canvas"] = function (request, data, root) {
  var i1400 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Components.Canvas' )
  var i1401 = data
  i1400.planeDistance = i1401[0]
  i1400.referencePixelsPerUnit = i1401[1]
  i1400.isFallbackOverlay = !!i1401[2]
  i1400.renderMode = i1401[3]
  i1400.renderOrder = i1401[4]
  i1400.sortingLayerName = i1401[5]
  i1400.sortingOrder = i1401[6]
  i1400.scaleFactor = i1401[7]
  request.r(i1401[8], i1401[9], 0, i1400, 'worldCamera')
  i1400.overrideSorting = !!i1401[10]
  i1400.pixelPerfect = !!i1401[11]
  i1400.targetDisplay = i1401[12]
  i1400.overridePixelPerfect = !!i1401[13]
  i1400.enabled = !!i1401[14]
  return i1400
}

Deserializers["UnityEngine.UI.GraphicRaycaster"] = function (request, data, root) {
  var i1402 = root || request.c( 'UnityEngine.UI.GraphicRaycaster' )
  var i1403 = data
  i1402.m_IgnoreReversedGraphics = !!i1403[0]
  i1402.m_BlockingObjects = i1403[1]
  i1402.m_BlockingMask = UnityEngine.LayerMask.FromIntegerValue( i1403[2] )
  return i1402
}

Deserializers["Luna.Unity.DTO.UnityEngine.Components.CanvasRenderer"] = function (request, data, root) {
  var i1404 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Components.CanvasRenderer' )
  var i1405 = data
  i1404.cullTransparentMesh = !!i1405[0]
  return i1404
}

Deserializers["UnityEngine.UI.Image"] = function (request, data, root) {
  var i1406 = root || request.c( 'UnityEngine.UI.Image' )
  var i1407 = data
  request.r(i1407[0], i1407[1], 0, i1406, 'm_Sprite')
  i1406.m_Type = i1407[2]
  i1406.m_PreserveAspect = !!i1407[3]
  i1406.m_FillCenter = !!i1407[4]
  i1406.m_FillMethod = i1407[5]
  i1406.m_FillAmount = i1407[6]
  i1406.m_FillClockwise = !!i1407[7]
  i1406.m_FillOrigin = i1407[8]
  i1406.m_UseSpriteMesh = !!i1407[9]
  i1406.m_PixelsPerUnitMultiplier = i1407[10]
  request.r(i1407[11], i1407[12], 0, i1406, 'm_Material')
  i1406.m_Maskable = !!i1407[13]
  i1406.m_Color = new pc.Color(i1407[14], i1407[15], i1407[16], i1407[17])
  i1406.m_RaycastTarget = !!i1407[18]
  i1406.m_RaycastPadding = new pc.Vec4( i1407[19], i1407[20], i1407[21], i1407[22] )
  return i1406
}

Deserializers["ChristmasBlockBlast.RoundedRectGraphic"] = function (request, data, root) {
  var i1408 = root || request.c( 'ChristmasBlockBlast.RoundedRectGraphic' )
  var i1409 = data
  i1408.Radius = i1409[0]
  i1408.BorderWidth = i1409[1]
  i1408.BorderColor = new pc.Color(i1409[2], i1409[3], i1409[4], i1409[5])
  request.r(i1409[6], i1409[7], 0, i1408, 'm_Material')
  i1408.m_Maskable = !!i1409[8]
  i1408.m_Color = new pc.Color(i1409[9], i1409[10], i1409[11], i1409[12])
  i1408.m_RaycastTarget = !!i1409[13]
  i1408.m_RaycastPadding = new pc.Vec4( i1409[14], i1409[15], i1409[16], i1409[17] )
  return i1408
}

Deserializers["ChristmasBlockBlast.ClearHintGraphic"] = function (request, data, root) {
  var i1410 = root || request.c( 'ChristmasBlockBlast.ClearHintGraphic' )
  var i1411 = data
  request.r(i1411[0], i1411[1], 0, i1410, 'm_Material')
  i1410.m_Maskable = !!i1411[2]
  i1410.m_Color = new pc.Color(i1411[3], i1411[4], i1411[5], i1411[6])
  i1410.m_RaycastTarget = !!i1411[7]
  i1410.m_RaycastPadding = new pc.Vec4( i1411[8], i1411[9], i1411[10], i1411[11] )
  return i1410
}

Deserializers["ChristmasBlockBlast.GuideOutlineGraphic"] = function (request, data, root) {
  var i1412 = root || request.c( 'ChristmasBlockBlast.GuideOutlineGraphic' )
  var i1413 = data
  request.r(i1413[0], i1413[1], 0, i1412, 'm_Material')
  i1412.m_Maskable = !!i1413[2]
  i1412.m_Color = new pc.Color(i1413[3], i1413[4], i1413[5], i1413[6])
  i1412.m_RaycastTarget = !!i1413[7]
  i1412.m_RaycastPadding = new pc.Vec4( i1413[8], i1413[9], i1413[10], i1413[11] )
  return i1412
}

Deserializers["UnityEngine.UI.Text"] = function (request, data, root) {
  var i1414 = root || request.c( 'UnityEngine.UI.Text' )
  var i1415 = data
  i1414.m_FontData = request.d('UnityEngine.UI.FontData', i1415[0], i1414.m_FontData)
  i1414.m_Text = i1415[1]
  request.r(i1415[2], i1415[3], 0, i1414, 'm_Material')
  i1414.m_Maskable = !!i1415[4]
  i1414.m_Color = new pc.Color(i1415[5], i1415[6], i1415[7], i1415[8])
  i1414.m_RaycastTarget = !!i1415[9]
  i1414.m_RaycastPadding = new pc.Vec4( i1415[10], i1415[11], i1415[12], i1415[13] )
  return i1414
}

Deserializers["UnityEngine.UI.FontData"] = function (request, data, root) {
  var i1416 = root || request.c( 'UnityEngine.UI.FontData' )
  var i1417 = data
  request.r(i1417[0], i1417[1], 0, i1416, 'm_Font')
  i1416.m_FontSize = i1417[2]
  i1416.m_FontStyle = i1417[3]
  i1416.m_BestFit = !!i1417[4]
  i1416.m_MinSize = i1417[5]
  i1416.m_MaxSize = i1417[6]
  i1416.m_Alignment = i1417[7]
  i1416.m_AlignByGeometry = !!i1417[8]
  i1416.m_RichText = !!i1417[9]
  i1416.m_HorizontalOverflow = i1417[10]
  i1416.m_VerticalOverflow = i1417[11]
  i1416.m_LineSpacing = i1417[12]
  return i1416
}

Deserializers["ChristmasBlockBlast.PieceDragController"] = function (request, data, root) {
  var i1418 = root || request.c( 'ChristmasBlockBlast.PieceDragController' )
  var i1419 = data
  request.r(i1419[0], i1419[1], 0, i1418, 'View')
  i1418.Slot = i1419[2]
  return i1418
}

Deserializers["UnityEngine.UI.Button"] = function (request, data, root) {
  var i1420 = root || request.c( 'UnityEngine.UI.Button' )
  var i1421 = data
  i1420.m_OnClick = request.d('UnityEngine.UI.Button+ButtonClickedEvent', i1421[0], i1420.m_OnClick)
  i1420.m_Navigation = request.d('UnityEngine.UI.Navigation', i1421[1], i1420.m_Navigation)
  i1420.m_Transition = i1421[2]
  i1420.m_Colors = request.d('UnityEngine.UI.ColorBlock', i1421[3], i1420.m_Colors)
  i1420.m_SpriteState = request.d('UnityEngine.UI.SpriteState', i1421[4], i1420.m_SpriteState)
  i1420.m_AnimationTriggers = request.d('UnityEngine.UI.AnimationTriggers', i1421[5], i1420.m_AnimationTriggers)
  i1420.m_Interactable = !!i1421[6]
  request.r(i1421[7], i1421[8], 0, i1420, 'm_TargetGraphic')
  return i1420
}

Deserializers["UnityEngine.UI.Button+ButtonClickedEvent"] = function (request, data, root) {
  var i1422 = root || request.c( 'UnityEngine.UI.Button+ButtonClickedEvent' )
  var i1423 = data
  i1422.m_PersistentCalls = request.d('UnityEngine.Events.PersistentCallGroup', i1423[0], i1422.m_PersistentCalls)
  return i1422
}

Deserializers["UnityEngine.Events.PersistentCallGroup"] = function (request, data, root) {
  var i1424 = root || request.c( 'UnityEngine.Events.PersistentCallGroup' )
  var i1425 = data
  var i1427 = i1425[0]
  var i1426 = new (System.Collections.Generic.List$1(Bridge.ns('UnityEngine.Events.PersistentCall')))
  for(var i = 0; i < i1427.length; i += 1) {
    i1426.add(request.d('UnityEngine.Events.PersistentCall', i1427[i + 0]));
  }
  i1424.m_Calls = i1426
  return i1424
}

Deserializers["UnityEngine.Events.PersistentCall"] = function (request, data, root) {
  var i1430 = root || request.c( 'UnityEngine.Events.PersistentCall' )
  var i1431 = data
  request.r(i1431[0], i1431[1], 0, i1430, 'm_Target')
  i1430.m_TargetAssemblyTypeName = i1431[2]
  i1430.m_MethodName = i1431[3]
  i1430.m_Mode = i1431[4]
  i1430.m_Arguments = request.d('UnityEngine.Events.ArgumentCache', i1431[5], i1430.m_Arguments)
  i1430.m_CallState = i1431[6]
  return i1430
}

Deserializers["UnityEngine.UI.Navigation"] = function (request, data, root) {
  var i1432 = root || request.c( 'UnityEngine.UI.Navigation' )
  var i1433 = data
  i1432.m_Mode = i1433[0]
  i1432.m_WrapAround = !!i1433[1]
  request.r(i1433[2], i1433[3], 0, i1432, 'm_SelectOnUp')
  request.r(i1433[4], i1433[5], 0, i1432, 'm_SelectOnDown')
  request.r(i1433[6], i1433[7], 0, i1432, 'm_SelectOnLeft')
  request.r(i1433[8], i1433[9], 0, i1432, 'm_SelectOnRight')
  return i1432
}

Deserializers["UnityEngine.UI.ColorBlock"] = function (request, data, root) {
  var i1434 = root || request.c( 'UnityEngine.UI.ColorBlock' )
  var i1435 = data
  i1434.m_NormalColor = new pc.Color(i1435[0], i1435[1], i1435[2], i1435[3])
  i1434.m_HighlightedColor = new pc.Color(i1435[4], i1435[5], i1435[6], i1435[7])
  i1434.m_PressedColor = new pc.Color(i1435[8], i1435[9], i1435[10], i1435[11])
  i1434.m_SelectedColor = new pc.Color(i1435[12], i1435[13], i1435[14], i1435[15])
  i1434.m_DisabledColor = new pc.Color(i1435[16], i1435[17], i1435[18], i1435[19])
  i1434.m_ColorMultiplier = i1435[20]
  i1434.m_FadeDuration = i1435[21]
  return i1434
}

Deserializers["UnityEngine.UI.SpriteState"] = function (request, data, root) {
  var i1436 = root || request.c( 'UnityEngine.UI.SpriteState' )
  var i1437 = data
  request.r(i1437[0], i1437[1], 0, i1436, 'm_HighlightedSprite')
  request.r(i1437[2], i1437[3], 0, i1436, 'm_PressedSprite')
  request.r(i1437[4], i1437[5], 0, i1436, 'm_SelectedSprite')
  request.r(i1437[6], i1437[7], 0, i1436, 'm_DisabledSprite')
  return i1436
}

Deserializers["UnityEngine.UI.AnimationTriggers"] = function (request, data, root) {
  var i1438 = root || request.c( 'UnityEngine.UI.AnimationTriggers' )
  var i1439 = data
  i1438.m_NormalTrigger = i1439[0]
  i1438.m_HighlightedTrigger = i1439[1]
  i1438.m_PressedTrigger = i1439[2]
  i1438.m_SelectedTrigger = i1439[3]
  i1438.m_DisabledTrigger = i1439[4]
  return i1438
}

Deserializers["UnityEngine.Events.ArgumentCache"] = function (request, data, root) {
  var i1440 = root || request.c( 'UnityEngine.Events.ArgumentCache' )
  var i1441 = data
  request.r(i1441[0], i1441[1], 0, i1440, 'm_ObjectArgument')
  i1440.m_ObjectArgumentAssemblyTypeName = i1441[2]
  i1440.m_IntArgument = i1441[3]
  i1440.m_FloatArgument = i1441[4]
  i1440.m_StringArgument = i1441[5]
  i1440.m_BoolArgument = !!i1441[6]
  return i1440
}

Deserializers["UnityEngine.EventSystems.EventSystem"] = function (request, data, root) {
  var i1442 = root || request.c( 'UnityEngine.EventSystems.EventSystem' )
  var i1443 = data
  request.r(i1443[0], i1443[1], 0, i1442, 'm_FirstSelected')
  i1442.m_sendNavigationEvents = !!i1443[2]
  i1442.m_DragThreshold = i1443[3]
  return i1442
}

Deserializers["UnityEngine.EventSystems.StandaloneInputModule"] = function (request, data, root) {
  var i1444 = root || request.c( 'UnityEngine.EventSystems.StandaloneInputModule' )
  var i1445 = data
  i1444.m_HorizontalAxis = i1445[0]
  i1444.m_VerticalAxis = i1445[1]
  i1444.m_SubmitButton = i1445[2]
  i1444.m_CancelButton = i1445[3]
  i1444.m_InputActionsPerSecond = i1445[4]
  i1444.m_RepeatDelay = i1445[5]
  i1444.m_ForceModuleActive = !!i1445[6]
  i1444.m_SendPointerHoverToParent = !!i1445[7]
  return i1444
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.RenderSettings"] = function (request, data, root) {
  var i1446 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Assets.RenderSettings' )
  var i1447 = data
  i1446.ambientIntensity = i1447[0]
  i1446.reflectionIntensity = i1447[1]
  i1446.ambientMode = i1447[2]
  i1446.ambientLight = new pc.Color(i1447[3], i1447[4], i1447[5], i1447[6])
  i1446.ambientSkyColor = new pc.Color(i1447[7], i1447[8], i1447[9], i1447[10])
  i1446.ambientGroundColor = new pc.Color(i1447[11], i1447[12], i1447[13], i1447[14])
  i1446.ambientEquatorColor = new pc.Color(i1447[15], i1447[16], i1447[17], i1447[18])
  i1446.fogColor = new pc.Color(i1447[19], i1447[20], i1447[21], i1447[22])
  i1446.fogEndDistance = i1447[23]
  i1446.fogStartDistance = i1447[24]
  i1446.fogDensity = i1447[25]
  i1446.fog = !!i1447[26]
  request.r(i1447[27], i1447[28], 0, i1446, 'skybox')
  i1446.fogMode = i1447[29]
  var i1449 = i1447[30]
  var i1448 = []
  for(var i = 0; i < i1449.length; i += 1) {
    i1448.push( request.d('Luna.Unity.DTO.UnityEngine.Assets.RenderSettings+Lightmap', i1449[i + 0]) );
  }
  i1446.lightmaps = i1448
  i1446.lightProbes = request.d('Luna.Unity.DTO.UnityEngine.Assets.RenderSettings+LightProbes', i1447[31], i1446.lightProbes)
  i1446.lightmapsMode = i1447[32]
  i1446.mixedBakeMode = i1447[33]
  i1446.environmentLightingMode = i1447[34]
  i1446.ambientProbe = new pc.SphericalHarmonicsL2(i1447[35])
  i1446.referenceAmbientProbe = new pc.SphericalHarmonicsL2(i1447[36])
  i1446.useReferenceAmbientProbe = !!i1447[37]
  request.r(i1447[38], i1447[39], 0, i1446, 'customReflection')
  request.r(i1447[40], i1447[41], 0, i1446, 'defaultReflection')
  i1446.defaultReflectionMode = i1447[42]
  i1446.defaultReflectionResolution = i1447[43]
  i1446.sunLightObjectId = i1447[44]
  i1446.pixelLightCount = i1447[45]
  i1446.defaultReflectionHDR = !!i1447[46]
  i1446.hasLightDataAsset = !!i1447[47]
  i1446.hasManualGenerate = !!i1447[48]
  return i1446
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.RenderSettings+Lightmap"] = function (request, data, root) {
  var i1452 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Assets.RenderSettings+Lightmap' )
  var i1453 = data
  request.r(i1453[0], i1453[1], 0, i1452, 'lightmapColor')
  request.r(i1453[2], i1453[3], 0, i1452, 'lightmapDirection')
  request.r(i1453[4], i1453[5], 0, i1452, 'shadowMask')
  return i1452
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.RenderSettings+LightProbes"] = function (request, data, root) {
  var i1454 = root || new UnityEngine.LightProbes()
  var i1455 = data
  return i1454
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.Shader"] = function (request, data, root) {
  var i1462 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Assets.Shader' )
  var i1463 = data
  var i1465 = i1463[0]
  var i1464 = new (System.Collections.Generic.List$1(Bridge.ns('Luna.Unity.DTO.UnityEngine.Assets.Shader+ShaderCompilationError')))
  for(var i = 0; i < i1465.length; i += 1) {
    i1464.add(request.d('Luna.Unity.DTO.UnityEngine.Assets.Shader+ShaderCompilationError', i1465[i + 0]));
  }
  i1462.ShaderCompilationErrors = i1464
  i1462.name = i1463[1]
  i1462.guid = i1463[2]
  var i1467 = i1463[3]
  var i1466 = []
  for(var i = 0; i < i1467.length; i += 1) {
    i1466.push( i1467[i + 0] );
  }
  i1462.shaderDefinedKeywords = i1466
  var i1469 = i1463[4]
  var i1468 = []
  for(var i = 0; i < i1469.length; i += 1) {
    i1468.push( request.d('Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass', i1469[i + 0]) );
  }
  i1462.passes = i1468
  var i1471 = i1463[5]
  var i1470 = []
  for(var i = 0; i < i1471.length; i += 1) {
    i1470.push( request.d('Luna.Unity.DTO.UnityEngine.Assets.Shader+UsePass', i1471[i + 0]) );
  }
  i1462.usePasses = i1470
  var i1473 = i1463[6]
  var i1472 = []
  for(var i = 0; i < i1473.length; i += 1) {
    i1472.push( request.d('Luna.Unity.DTO.UnityEngine.Assets.Shader+DefaultParameterValue', i1473[i + 0]) );
  }
  i1462.defaultParameterValues = i1472
  request.r(i1463[7], i1463[8], 0, i1462, 'unityFallbackShader')
  i1462.readDepth = !!i1463[9]
  i1462.hasDepthOnlyPass = !!i1463[10]
  i1462.isCreatedByShaderGraph = !!i1463[11]
  i1462.disableBatching = !!i1463[12]
  i1462.compiled = !!i1463[13]
  return i1462
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.Shader+ShaderCompilationError"] = function (request, data, root) {
  var i1476 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Assets.Shader+ShaderCompilationError' )
  var i1477 = data
  i1476.shaderName = i1477[0]
  i1476.errorMessage = i1477[1]
  return i1476
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass"] = function (request, data, root) {
  var i1482 = root || new pc.UnityShaderPass()
  var i1483 = data
  i1482.id = i1483[0]
  i1482.subShaderIndex = i1483[1]
  i1482.name = i1483[2]
  i1482.passType = i1483[3]
  i1482.grabPassTextureName = i1483[4]
  i1482.usePass = !!i1483[5]
  i1482.zTest = request.d('Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+Value', i1483[6], i1482.zTest)
  i1482.zWrite = request.d('Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+Value', i1483[7], i1482.zWrite)
  i1482.culling = request.d('Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+Value', i1483[8], i1482.culling)
  i1482.blending = request.d('Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+Blending', i1483[9], i1482.blending)
  i1482.alphaBlending = request.d('Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+Blending', i1483[10], i1482.alphaBlending)
  i1482.colorWriteMask = request.d('Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+Value', i1483[11], i1482.colorWriteMask)
  i1482.offsetUnits = request.d('Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+Value', i1483[12], i1482.offsetUnits)
  i1482.offsetFactor = request.d('Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+Value', i1483[13], i1482.offsetFactor)
  i1482.stencilRef = request.d('Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+Value', i1483[14], i1482.stencilRef)
  i1482.stencilReadMask = request.d('Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+Value', i1483[15], i1482.stencilReadMask)
  i1482.stencilWriteMask = request.d('Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+Value', i1483[16], i1482.stencilWriteMask)
  i1482.stencilOp = request.d('Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+StencilOp', i1483[17], i1482.stencilOp)
  i1482.stencilOpFront = request.d('Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+StencilOp', i1483[18], i1482.stencilOpFront)
  i1482.stencilOpBack = request.d('Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+StencilOp', i1483[19], i1482.stencilOpBack)
  var i1485 = i1483[20]
  var i1484 = []
  for(var i = 0; i < i1485.length; i += 1) {
    i1484.push( request.d('Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+Tag', i1485[i + 0]) );
  }
  i1482.tags = i1484
  var i1487 = i1483[21]
  var i1486 = []
  for(var i = 0; i < i1487.length; i += 1) {
    i1486.push( i1487[i + 0] );
  }
  i1482.passDefinedKeywords = i1486
  var i1489 = i1483[22]
  var i1488 = []
  for(var i = 0; i < i1489.length; i += 1) {
    i1488.push( request.d('Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+KeywordGroup', i1489[i + 0]) );
  }
  i1482.passDefinedKeywordGroups = i1488
  var i1491 = i1483[23]
  var i1490 = []
  for(var i = 0; i < i1491.length; i += 1) {
    i1490.push( request.d('Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+Variant', i1491[i + 0]) );
  }
  i1482.variants = i1490
  var i1493 = i1483[24]
  var i1492 = []
  for(var i = 0; i < i1493.length; i += 1) {
    i1492.push( request.d('Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+Variant', i1493[i + 0]) );
  }
  i1482.excludedVariants = i1492
  i1482.hasDepthReader = !!i1483[25]
  return i1482
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+Value"] = function (request, data, root) {
  var i1494 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+Value' )
  var i1495 = data
  i1494.val = i1495[0]
  i1494.name = i1495[1]
  return i1494
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+Blending"] = function (request, data, root) {
  var i1496 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+Blending' )
  var i1497 = data
  i1496.src = request.d('Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+Value', i1497[0], i1496.src)
  i1496.dst = request.d('Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+Value', i1497[1], i1496.dst)
  i1496.op = request.d('Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+Value', i1497[2], i1496.op)
  return i1496
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+StencilOp"] = function (request, data, root) {
  var i1498 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+StencilOp' )
  var i1499 = data
  i1498.pass = request.d('Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+Value', i1499[0], i1498.pass)
  i1498.fail = request.d('Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+Value', i1499[1], i1498.fail)
  i1498.zFail = request.d('Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+Value', i1499[2], i1498.zFail)
  i1498.comp = request.d('Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+Value', i1499[3], i1498.comp)
  return i1498
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+Tag"] = function (request, data, root) {
  var i1502 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+Tag' )
  var i1503 = data
  i1502.name = i1503[0]
  i1502.value = i1503[1]
  return i1502
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+KeywordGroup"] = function (request, data, root) {
  var i1506 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+KeywordGroup' )
  var i1507 = data
  var i1509 = i1507[0]
  var i1508 = []
  for(var i = 0; i < i1509.length; i += 1) {
    i1508.push( i1509[i + 0] );
  }
  i1506.keywords = i1508
  i1506.hasDiscard = !!i1507[1]
  return i1506
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+Variant"] = function (request, data, root) {
  var i1512 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+Variant' )
  var i1513 = data
  i1512.passId = i1513[0]
  i1512.subShaderIndex = i1513[1]
  var i1515 = i1513[2]
  var i1514 = []
  for(var i = 0; i < i1515.length; i += 1) {
    i1514.push( i1515[i + 0] );
  }
  i1512.keywords = i1514
  i1512.vertexProgram = i1513[3]
  i1512.fragmentProgram = i1513[4]
  i1512.exportedForWebGl2 = !!i1513[5]
  i1512.readDepth = !!i1513[6]
  return i1512
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.Shader+UsePass"] = function (request, data, root) {
  var i1518 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Assets.Shader+UsePass' )
  var i1519 = data
  request.r(i1519[0], i1519[1], 0, i1518, 'shader')
  i1518.pass = i1519[2]
  return i1518
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.Shader+DefaultParameterValue"] = function (request, data, root) {
  var i1522 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Assets.Shader+DefaultParameterValue' )
  var i1523 = data
  i1522.name = i1523[0]
  i1522.type = i1523[1]
  i1522.value = new pc.Vec4( i1523[2], i1523[3], i1523[4], i1523[5] )
  i1522.textureValue = i1523[6]
  i1522.shaderPropertyFlag = i1523[7]
  return i1522
}

Deserializers["Luna.Unity.DTO.UnityEngine.Textures.Sprite"] = function (request, data, root) {
  var i1524 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Textures.Sprite' )
  var i1525 = data
  i1524.name = i1525[0]
  request.r(i1525[1], i1525[2], 0, i1524, 'texture')
  i1524.aabb = i1525[3]
  i1524.vertices = i1525[4]
  i1524.triangles = i1525[5]
  i1524.textureRect = UnityEngine.Rect.MinMaxRect(i1525[6], i1525[7], i1525[8], i1525[9])
  i1524.packedRect = UnityEngine.Rect.MinMaxRect(i1525[10], i1525[11], i1525[12], i1525[13])
  i1524.border = new pc.Vec4( i1525[14], i1525[15], i1525[16], i1525[17] )
  i1524.transparency = i1525[18]
  i1524.bounds = i1525[19]
  i1524.pixelsPerUnit = i1525[20]
  i1524.textureWidth = i1525[21]
  i1524.textureHeight = i1525[22]
  i1524.nativeSize = new pc.Vec2( i1525[23], i1525[24] )
  i1524.pivot = new pc.Vec2( i1525[25], i1525[26] )
  i1524.textureRectOffset = new pc.Vec2( i1525[27], i1525[28] )
  return i1524
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.AudioClip"] = function (request, data, root) {
  var i1526 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Assets.AudioClip' )
  var i1527 = data
  i1526.name = i1527[0]
  return i1526
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.Font"] = function (request, data, root) {
  var i1528 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Assets.Font' )
  var i1529 = data
  i1528.name = i1529[0]
  i1528.ascent = i1529[1]
  i1528.originalLineHeight = i1529[2]
  i1528.fontSize = i1529[3]
  var i1531 = i1529[4]
  var i1530 = []
  for(var i = 0; i < i1531.length; i += 1) {
    i1530.push( request.d('Luna.Unity.DTO.UnityEngine.Assets.Font+CharacterInfo', i1531[i + 0]) );
  }
  i1528.characterInfo = i1530
  request.r(i1529[5], i1529[6], 0, i1528, 'texture')
  i1528.originalFontSize = i1529[7]
  return i1528
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.Font+CharacterInfo"] = function (request, data, root) {
  var i1534 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Assets.Font+CharacterInfo' )
  var i1535 = data
  i1534.index = i1535[0]
  i1534.advance = i1535[1]
  i1534.bearing = i1535[2]
  i1534.glyphWidth = i1535[3]
  i1534.glyphHeight = i1535[4]
  i1534.minX = i1535[5]
  i1534.maxX = i1535[6]
  i1534.minY = i1535[7]
  i1534.maxY = i1535[8]
  i1534.uvBottomLeftX = i1535[9]
  i1534.uvBottomLeftY = i1535[10]
  i1534.uvBottomRightX = i1535[11]
  i1534.uvBottomRightY = i1535[12]
  i1534.uvTopLeftX = i1535[13]
  i1534.uvTopLeftY = i1535[14]
  i1534.uvTopRightX = i1535[15]
  i1534.uvTopRightY = i1535[16]
  return i1534
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.TextAsset"] = function (request, data, root) {
  var i1536 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Assets.TextAsset' )
  var i1537 = data
  i1536.name = i1537[0]
  i1536.bytes64 = i1537[1]
  i1536.data = i1537[2]
  return i1536
}

Deserializers["ChristmasBlockBlast.ChristmasBlockBlastConfig"] = function (request, data, root) {
  var i1538 = root || request.c( 'ChristmasBlockBlast.ChristmasBlockBlastConfig' )
  var i1539 = data
  i1538.FirstTargetRequiredCount = i1539[0]
  i1538.SecondTargetRequiredCount = i1539[1]
  i1538.RandomTargetItems = !!i1539[2]
  i1538.FirstTargetItem = i1539[3]
  i1538.SecondTargetItem = i1539[4]
  request.r(i1539[5], i1539[6], 0, i1538, 'SuccessLogo')
  return i1538
}

Deserializers["ChristmasBlockBlast.ChristmasAssetCatalog"] = function (request, data, root) {
  var i1540 = root || request.c( 'ChristmasBlockBlast.ChristmasAssetCatalog' )
  var i1541 = data
  var i1543 = i1541[0]
  var i1542 = []
  for(var i = 0; i < i1543.length; i += 2) {
  request.r(i1543[i + 0], i1543[i + 1], 2, i1542, '')
  }
  i1540.Sprites = i1542
  var i1545 = i1541[1]
  var i1544 = []
  for(var i = 0; i < i1545.length; i += 2) {
  request.r(i1545[i + 0], i1545[i + 1], 2, i1544, '')
  }
  i1540.Sounds = i1544
  var i1547 = i1541[2]
  var i1546 = []
  for(var i = 0; i < i1547.length; i += 2) {
  request.r(i1547[i + 0], i1547[i + 1], 2, i1546, '')
  }
  i1540.Skeletons = i1546
  request.r(i1541[3], i1541[4], 0, i1540, 'SpineMaterial')
  request.r(i1541[5], i1541[6], 0, i1540, 'FlowLightMaterial')
  return i1540
}

Deserializers["Spine.Unity.SkeletonDataAsset"] = function (request, data, root) {
  var i1554 = root || request.c( 'Spine.Unity.SkeletonDataAsset' )
  var i1555 = data
  var i1557 = i1555[0]
  var i1556 = []
  for(var i = 0; i < i1557.length; i += 2) {
  request.r(i1557[i + 0], i1557[i + 1], 2, i1556, '')
  }
  i1554.atlasAssets = i1556
  i1554.scale = i1555[1]
  request.r(i1555[2], i1555[3], 0, i1554, 'skeletonJSON')
  i1554.isUpgradingBlendModeMaterials = !!i1555[4]
  i1554.blendModeMaterials = request.d('Spine.Unity.BlendModeMaterials', i1555[5], i1554.blendModeMaterials)
  var i1559 = i1555[6]
  var i1558 = new (System.Collections.Generic.List$1(Bridge.ns('Spine.Unity.SkeletonDataModifierAsset')))
  for(var i = 0; i < i1559.length; i += 2) {
  request.r(i1559[i + 0], i1559[i + 1], 1, i1558, '')
  }
  i1554.skeletonDataModifiers = i1558
  var i1561 = i1555[7]
  var i1560 = []
  for(var i = 0; i < i1561.length; i += 1) {
    i1560.push( i1561[i + 0] );
  }
  i1554.fromAnimation = i1560
  var i1563 = i1555[8]
  var i1562 = []
  for(var i = 0; i < i1563.length; i += 1) {
    i1562.push( i1563[i + 0] );
  }
  i1554.toAnimation = i1562
  i1554.duration = i1555[9]
  i1554.defaultMix = i1555[10]
  request.r(i1555[11], i1555[12], 0, i1554, 'controller')
  return i1554
}

Deserializers["Spine.Unity.BlendModeMaterials"] = function (request, data, root) {
  var i1566 = root || request.c( 'Spine.Unity.BlendModeMaterials' )
  var i1567 = data
  i1566.applyAdditiveMaterial = !!i1567[0]
  var i1569 = i1567[1]
  var i1568 = new (System.Collections.Generic.List$1(Bridge.ns('Spine.Unity.BlendModeMaterials+ReplacementMaterial')))
  for(var i = 0; i < i1569.length; i += 1) {
    i1568.add(request.d('Spine.Unity.BlendModeMaterials+ReplacementMaterial', i1569[i + 0]));
  }
  i1566.additiveMaterials = i1568
  var i1571 = i1567[2]
  var i1570 = new (System.Collections.Generic.List$1(Bridge.ns('Spine.Unity.BlendModeMaterials+ReplacementMaterial')))
  for(var i = 0; i < i1571.length; i += 1) {
    i1570.add(request.d('Spine.Unity.BlendModeMaterials+ReplacementMaterial', i1571[i + 0]));
  }
  i1566.multiplyMaterials = i1570
  var i1573 = i1567[3]
  var i1572 = new (System.Collections.Generic.List$1(Bridge.ns('Spine.Unity.BlendModeMaterials+ReplacementMaterial')))
  for(var i = 0; i < i1573.length; i += 1) {
    i1572.add(request.d('Spine.Unity.BlendModeMaterials+ReplacementMaterial', i1573[i + 0]));
  }
  i1566.screenMaterials = i1572
  i1566.requiresBlendModeMaterials = !!i1567[4]
  return i1566
}

Deserializers["Spine.Unity.BlendModeMaterials+ReplacementMaterial"] = function (request, data, root) {
  var i1576 = root || request.c( 'Spine.Unity.BlendModeMaterials+ReplacementMaterial' )
  var i1577 = data
  i1576.pageName = i1577[0]
  request.r(i1577[1], i1577[2], 0, i1576, 'material')
  return i1576
}

Deserializers["Spine.Unity.SpineAtlasAsset"] = function (request, data, root) {
  var i1580 = root || request.c( 'Spine.Unity.SpineAtlasAsset' )
  var i1581 = data
  request.r(i1581[0], i1581[1], 0, i1580, 'atlasFile')
  var i1583 = i1581[2]
  var i1582 = []
  for(var i = 0; i < i1583.length; i += 2) {
  request.r(i1583[i + 0], i1583[i + 1], 2, i1582, '')
  }
  i1580.materials = i1582
  return i1580
}

Deserializers["DG.Tweening.Core.DOTweenSettings"] = function (request, data, root) {
  var i1586 = root || request.c( 'DG.Tweening.Core.DOTweenSettings' )
  var i1587 = data
  i1586.useSafeMode = !!i1587[0]
  i1586.safeModeOptions = request.d('DG.Tweening.Core.DOTweenSettings+SafeModeOptions', i1587[1], i1586.safeModeOptions)
  i1586.timeScale = i1587[2]
  i1586.unscaledTimeScale = i1587[3]
  i1586.useSmoothDeltaTime = !!i1587[4]
  i1586.maxSmoothUnscaledTime = i1587[5]
  i1586.rewindCallbackMode = i1587[6]
  i1586.showUnityEditorReport = !!i1587[7]
  i1586.logBehaviour = i1587[8]
  i1586.drawGizmos = !!i1587[9]
  i1586.defaultRecyclable = !!i1587[10]
  i1586.defaultAutoPlay = i1587[11]
  i1586.defaultUpdateType = i1587[12]
  i1586.defaultTimeScaleIndependent = !!i1587[13]
  i1586.defaultEaseType = i1587[14]
  i1586.defaultEaseOvershootOrAmplitude = i1587[15]
  i1586.defaultEasePeriod = i1587[16]
  i1586.defaultAutoKill = !!i1587[17]
  i1586.defaultLoopType = i1587[18]
  i1586.debugMode = !!i1587[19]
  i1586.debugStoreTargetId = !!i1587[20]
  i1586.showPreviewPanel = !!i1587[21]
  i1586.storeSettingsLocation = i1587[22]
  i1586.modules = request.d('DG.Tweening.Core.DOTweenSettings+ModulesSetup', i1587[23], i1586.modules)
  i1586.createASMDEF = !!i1587[24]
  i1586.showPlayingTweens = !!i1587[25]
  i1586.showPausedTweens = !!i1587[26]
  return i1586
}

Deserializers["DG.Tweening.Core.DOTweenSettings+SafeModeOptions"] = function (request, data, root) {
  var i1588 = root || request.c( 'DG.Tweening.Core.DOTweenSettings+SafeModeOptions' )
  var i1589 = data
  i1588.logBehaviour = i1589[0]
  i1588.nestedTweenFailureBehaviour = i1589[1]
  return i1588
}

Deserializers["DG.Tweening.Core.DOTweenSettings+ModulesSetup"] = function (request, data, root) {
  var i1590 = root || request.c( 'DG.Tweening.Core.DOTweenSettings+ModulesSetup' )
  var i1591 = data
  i1590.showPanel = !!i1591[0]
  i1590.audioEnabled = !!i1591[1]
  i1590.physicsEnabled = !!i1591[2]
  i1590.physics2DEnabled = !!i1591[3]
  i1590.spriteEnabled = !!i1591[4]
  i1590.uiEnabled = !!i1591[5]
  i1590.textMeshProEnabled = !!i1591[6]
  i1590.tk2DEnabled = !!i1591[7]
  i1590.deAudioEnabled = !!i1591[8]
  i1590.deUnityExtendedEnabled = !!i1591[9]
  i1590.epoOutlineEnabled = !!i1591[10]
  return i1590
}

Deserializers["TMPro.TMP_Settings"] = function (request, data, root) {
  var i1592 = root || request.c( 'TMPro.TMP_Settings' )
  var i1593 = data
  i1592.m_enableWordWrapping = !!i1593[0]
  i1592.m_enableKerning = !!i1593[1]
  i1592.m_enableExtraPadding = !!i1593[2]
  i1592.m_enableTintAllSprites = !!i1593[3]
  i1592.m_enableParseEscapeCharacters = !!i1593[4]
  i1592.m_EnableRaycastTarget = !!i1593[5]
  i1592.m_GetFontFeaturesAtRuntime = !!i1593[6]
  i1592.m_missingGlyphCharacter = i1593[7]
  i1592.m_warningsDisabled = !!i1593[8]
  request.r(i1593[9], i1593[10], 0, i1592, 'm_defaultFontAsset')
  i1592.m_defaultFontAssetPath = i1593[11]
  i1592.m_defaultFontSize = i1593[12]
  i1592.m_defaultAutoSizeMinRatio = i1593[13]
  i1592.m_defaultAutoSizeMaxRatio = i1593[14]
  i1592.m_defaultTextMeshProTextContainerSize = new pc.Vec2( i1593[15], i1593[16] )
  i1592.m_defaultTextMeshProUITextContainerSize = new pc.Vec2( i1593[17], i1593[18] )
  i1592.m_autoSizeTextContainer = !!i1593[19]
  i1592.m_IsTextObjectScaleStatic = !!i1593[20]
  var i1595 = i1593[21]
  var i1594 = new (System.Collections.Generic.List$1(Bridge.ns('TMPro.TMP_FontAsset')))
  for(var i = 0; i < i1595.length; i += 2) {
  request.r(i1595[i + 0], i1595[i + 1], 1, i1594, '')
  }
  i1592.m_fallbackFontAssets = i1594
  i1592.m_matchMaterialPreset = !!i1593[22]
  request.r(i1593[23], i1593[24], 0, i1592, 'm_defaultSpriteAsset')
  i1592.m_defaultSpriteAssetPath = i1593[25]
  i1592.m_enableEmojiSupport = !!i1593[26]
  i1592.m_MissingCharacterSpriteUnicode = i1593[27]
  i1592.m_defaultColorGradientPresetsPath = i1593[28]
  request.r(i1593[29], i1593[30], 0, i1592, 'm_defaultStyleSheet')
  i1592.m_StyleSheetsResourcePath = i1593[31]
  request.r(i1593[32], i1593[33], 0, i1592, 'm_leadingCharacters')
  request.r(i1593[34], i1593[35], 0, i1592, 'm_followingCharacters')
  i1592.m_UseModernHangulLineBreakingRules = !!i1593[36]
  return i1592
}

Deserializers["TMPro.TMP_FontAsset"] = function (request, data, root) {
  var i1598 = root || request.c( 'TMPro.TMP_FontAsset' )
  var i1599 = data
  request.r(i1599[0], i1599[1], 0, i1598, 'atlas')
  i1598.normalStyle = i1599[2]
  i1598.normalSpacingOffset = i1599[3]
  i1598.boldStyle = i1599[4]
  i1598.boldSpacing = i1599[5]
  i1598.italicStyle = i1599[6]
  i1598.tabSize = i1599[7]
  i1598.hashCode = i1599[8]
  request.r(i1599[9], i1599[10], 0, i1598, 'material')
  i1598.materialHashCode = i1599[11]
  i1598.m_Version = i1599[12]
  i1598.m_SourceFontFileGUID = i1599[13]
  request.r(i1599[14], i1599[15], 0, i1598, 'm_SourceFontFile_EditorRef')
  request.r(i1599[16], i1599[17], 0, i1598, 'm_SourceFontFile')
  i1598.m_AtlasPopulationMode = i1599[18]
  i1598.m_FaceInfo = request.d('UnityEngine.TextCore.FaceInfo', i1599[19], i1598.m_FaceInfo)
  var i1601 = i1599[20]
  var i1600 = new (System.Collections.Generic.List$1(Bridge.ns('UnityEngine.TextCore.Glyph')))
  for(var i = 0; i < i1601.length; i += 1) {
    i1600.add(request.d('UnityEngine.TextCore.Glyph', i1601[i + 0]));
  }
  i1598.m_GlyphTable = i1600
  var i1603 = i1599[21]
  var i1602 = new (System.Collections.Generic.List$1(Bridge.ns('TMPro.TMP_Character')))
  for(var i = 0; i < i1603.length; i += 1) {
    i1602.add(request.d('TMPro.TMP_Character', i1603[i + 0]));
  }
  i1598.m_CharacterTable = i1602
  var i1605 = i1599[22]
  var i1604 = []
  for(var i = 0; i < i1605.length; i += 2) {
  request.r(i1605[i + 0], i1605[i + 1], 2, i1604, '')
  }
  i1598.m_AtlasTextures = i1604
  i1598.m_AtlasTextureIndex = i1599[23]
  i1598.m_IsMultiAtlasTexturesEnabled = !!i1599[24]
  i1598.m_ClearDynamicDataOnBuild = !!i1599[25]
  var i1607 = i1599[26]
  var i1606 = new (System.Collections.Generic.List$1(Bridge.ns('UnityEngine.TextCore.GlyphRect')))
  for(var i = 0; i < i1607.length; i += 1) {
    i1606.add(request.d('UnityEngine.TextCore.GlyphRect', i1607[i + 0]));
  }
  i1598.m_UsedGlyphRects = i1606
  var i1609 = i1599[27]
  var i1608 = new (System.Collections.Generic.List$1(Bridge.ns('UnityEngine.TextCore.GlyphRect')))
  for(var i = 0; i < i1609.length; i += 1) {
    i1608.add(request.d('UnityEngine.TextCore.GlyphRect', i1609[i + 0]));
  }
  i1598.m_FreeGlyphRects = i1608
  i1598.m_fontInfo = request.d('TMPro.FaceInfo_Legacy', i1599[28], i1598.m_fontInfo)
  i1598.m_AtlasWidth = i1599[29]
  i1598.m_AtlasHeight = i1599[30]
  i1598.m_AtlasPadding = i1599[31]
  i1598.m_AtlasRenderMode = i1599[32]
  var i1611 = i1599[33]
  var i1610 = new (System.Collections.Generic.List$1(Bridge.ns('TMPro.TMP_Glyph')))
  for(var i = 0; i < i1611.length; i += 1) {
    i1610.add(request.d('TMPro.TMP_Glyph', i1611[i + 0]));
  }
  i1598.m_glyphInfoList = i1610
  i1598.m_KerningTable = request.d('TMPro.KerningTable', i1599[34], i1598.m_KerningTable)
  i1598.m_FontFeatureTable = request.d('TMPro.TMP_FontFeatureTable', i1599[35], i1598.m_FontFeatureTable)
  var i1613 = i1599[36]
  var i1612 = new (System.Collections.Generic.List$1(Bridge.ns('TMPro.TMP_FontAsset')))
  for(var i = 0; i < i1613.length; i += 2) {
  request.r(i1613[i + 0], i1613[i + 1], 1, i1612, '')
  }
  i1598.fallbackFontAssets = i1612
  var i1615 = i1599[37]
  var i1614 = new (System.Collections.Generic.List$1(Bridge.ns('TMPro.TMP_FontAsset')))
  for(var i = 0; i < i1615.length; i += 2) {
  request.r(i1615[i + 0], i1615[i + 1], 1, i1614, '')
  }
  i1598.m_FallbackFontAssetTable = i1614
  i1598.m_CreationSettings = request.d('TMPro.FontAssetCreationSettings', i1599[38], i1598.m_CreationSettings)
  var i1617 = i1599[39]
  var i1616 = []
  for(var i = 0; i < i1617.length; i += 1) {
    i1616.push( request.d('TMPro.TMP_FontWeightPair', i1617[i + 0]) );
  }
  i1598.m_FontWeightTable = i1616
  var i1619 = i1599[40]
  var i1618 = []
  for(var i = 0; i < i1619.length; i += 1) {
    i1618.push( request.d('TMPro.TMP_FontWeightPair', i1619[i + 0]) );
  }
  i1598.fontWeights = i1618
  return i1598
}

Deserializers["UnityEngine.TextCore.FaceInfo"] = function (request, data, root) {
  var i1620 = root || request.c( 'UnityEngine.TextCore.FaceInfo' )
  var i1621 = data
  i1620.m_FaceIndex = i1621[0]
  i1620.m_FamilyName = i1621[1]
  i1620.m_StyleName = i1621[2]
  i1620.m_PointSize = i1621[3]
  i1620.m_Scale = i1621[4]
  i1620.m_UnitsPerEM = i1621[5]
  i1620.m_LineHeight = i1621[6]
  i1620.m_AscentLine = i1621[7]
  i1620.m_CapLine = i1621[8]
  i1620.m_MeanLine = i1621[9]
  i1620.m_Baseline = i1621[10]
  i1620.m_DescentLine = i1621[11]
  i1620.m_SuperscriptOffset = i1621[12]
  i1620.m_SuperscriptSize = i1621[13]
  i1620.m_SubscriptOffset = i1621[14]
  i1620.m_SubscriptSize = i1621[15]
  i1620.m_UnderlineOffset = i1621[16]
  i1620.m_UnderlineThickness = i1621[17]
  i1620.m_StrikethroughOffset = i1621[18]
  i1620.m_StrikethroughThickness = i1621[19]
  i1620.m_TabWidth = i1621[20]
  return i1620
}

Deserializers["UnityEngine.TextCore.Glyph"] = function (request, data, root) {
  var i1624 = root || request.c( 'UnityEngine.TextCore.Glyph' )
  var i1625 = data
  i1624.m_Index = i1625[0]
  i1624.m_Metrics = request.d('UnityEngine.TextCore.GlyphMetrics', i1625[1], i1624.m_Metrics)
  i1624.m_GlyphRect = request.d('UnityEngine.TextCore.GlyphRect', i1625[2], i1624.m_GlyphRect)
  i1624.m_Scale = i1625[3]
  i1624.m_AtlasIndex = i1625[4]
  i1624.m_ClassDefinitionType = i1625[5]
  return i1624
}

Deserializers["UnityEngine.TextCore.GlyphMetrics"] = function (request, data, root) {
  var i1626 = root || request.c( 'UnityEngine.TextCore.GlyphMetrics' )
  var i1627 = data
  i1626.m_Width = i1627[0]
  i1626.m_Height = i1627[1]
  i1626.m_HorizontalBearingX = i1627[2]
  i1626.m_HorizontalBearingY = i1627[3]
  i1626.m_HorizontalAdvance = i1627[4]
  return i1626
}

Deserializers["UnityEngine.TextCore.GlyphRect"] = function (request, data, root) {
  var i1628 = root || request.c( 'UnityEngine.TextCore.GlyphRect' )
  var i1629 = data
  i1628.m_X = i1629[0]
  i1628.m_Y = i1629[1]
  i1628.m_Width = i1629[2]
  i1628.m_Height = i1629[3]
  return i1628
}

Deserializers["TMPro.TMP_Character"] = function (request, data, root) {
  var i1632 = root || request.c( 'TMPro.TMP_Character' )
  var i1633 = data
  i1632.m_ElementType = i1633[0]
  i1632.m_Unicode = i1633[1]
  i1632.m_GlyphIndex = i1633[2]
  i1632.m_Scale = i1633[3]
  return i1632
}

Deserializers["TMPro.FaceInfo_Legacy"] = function (request, data, root) {
  var i1638 = root || request.c( 'TMPro.FaceInfo_Legacy' )
  var i1639 = data
  i1638.Name = i1639[0]
  i1638.PointSize = i1639[1]
  i1638.Scale = i1639[2]
  i1638.CharacterCount = i1639[3]
  i1638.LineHeight = i1639[4]
  i1638.Baseline = i1639[5]
  i1638.Ascender = i1639[6]
  i1638.CapHeight = i1639[7]
  i1638.Descender = i1639[8]
  i1638.CenterLine = i1639[9]
  i1638.SuperscriptOffset = i1639[10]
  i1638.SubscriptOffset = i1639[11]
  i1638.SubSize = i1639[12]
  i1638.Underline = i1639[13]
  i1638.UnderlineThickness = i1639[14]
  i1638.strikethrough = i1639[15]
  i1638.strikethroughThickness = i1639[16]
  i1638.TabWidth = i1639[17]
  i1638.Padding = i1639[18]
  i1638.AtlasWidth = i1639[19]
  i1638.AtlasHeight = i1639[20]
  return i1638
}

Deserializers["TMPro.TMP_Glyph"] = function (request, data, root) {
  var i1642 = root || request.c( 'TMPro.TMP_Glyph' )
  var i1643 = data
  i1642.id = i1643[0]
  i1642.x = i1643[1]
  i1642.y = i1643[2]
  i1642.width = i1643[3]
  i1642.height = i1643[4]
  i1642.xOffset = i1643[5]
  i1642.yOffset = i1643[6]
  i1642.xAdvance = i1643[7]
  i1642.scale = i1643[8]
  return i1642
}

Deserializers["TMPro.KerningTable"] = function (request, data, root) {
  var i1644 = root || request.c( 'TMPro.KerningTable' )
  var i1645 = data
  var i1647 = i1645[0]
  var i1646 = new (System.Collections.Generic.List$1(Bridge.ns('TMPro.KerningPair')))
  for(var i = 0; i < i1647.length; i += 1) {
    i1646.add(request.d('TMPro.KerningPair', i1647[i + 0]));
  }
  i1644.kerningPairs = i1646
  return i1644
}

Deserializers["TMPro.KerningPair"] = function (request, data, root) {
  var i1650 = root || request.c( 'TMPro.KerningPair' )
  var i1651 = data
  i1650.xOffset = i1651[0]
  i1650.m_FirstGlyph = i1651[1]
  i1650.m_FirstGlyphAdjustments = request.d('TMPro.GlyphValueRecord_Legacy', i1651[2], i1650.m_FirstGlyphAdjustments)
  i1650.m_SecondGlyph = i1651[3]
  i1650.m_SecondGlyphAdjustments = request.d('TMPro.GlyphValueRecord_Legacy', i1651[4], i1650.m_SecondGlyphAdjustments)
  i1650.m_IgnoreSpacingAdjustments = !!i1651[5]
  return i1650
}

Deserializers["TMPro.TMP_FontFeatureTable"] = function (request, data, root) {
  var i1652 = root || request.c( 'TMPro.TMP_FontFeatureTable' )
  var i1653 = data
  var i1655 = i1653[0]
  var i1654 = new (System.Collections.Generic.List$1(Bridge.ns('TMPro.TMP_GlyphPairAdjustmentRecord')))
  for(var i = 0; i < i1655.length; i += 1) {
    i1654.add(request.d('TMPro.TMP_GlyphPairAdjustmentRecord', i1655[i + 0]));
  }
  i1652.m_GlyphPairAdjustmentRecords = i1654
  return i1652
}

Deserializers["TMPro.TMP_GlyphPairAdjustmentRecord"] = function (request, data, root) {
  var i1658 = root || request.c( 'TMPro.TMP_GlyphPairAdjustmentRecord' )
  var i1659 = data
  i1658.m_FirstAdjustmentRecord = request.d('TMPro.TMP_GlyphAdjustmentRecord', i1659[0], i1658.m_FirstAdjustmentRecord)
  i1658.m_SecondAdjustmentRecord = request.d('TMPro.TMP_GlyphAdjustmentRecord', i1659[1], i1658.m_SecondAdjustmentRecord)
  i1658.m_FeatureLookupFlags = i1659[2]
  return i1658
}

Deserializers["TMPro.TMP_GlyphAdjustmentRecord"] = function (request, data, root) {
  var i1660 = root || request.c( 'TMPro.TMP_GlyphAdjustmentRecord' )
  var i1661 = data
  i1660.m_GlyphIndex = i1661[0]
  i1660.m_GlyphValueRecord = request.d('TMPro.TMP_GlyphValueRecord', i1661[1], i1660.m_GlyphValueRecord)
  return i1660
}

Deserializers["TMPro.TMP_GlyphValueRecord"] = function (request, data, root) {
  var i1662 = root || request.c( 'TMPro.TMP_GlyphValueRecord' )
  var i1663 = data
  i1662.m_XPlacement = i1663[0]
  i1662.m_YPlacement = i1663[1]
  i1662.m_XAdvance = i1663[2]
  i1662.m_YAdvance = i1663[3]
  return i1662
}

Deserializers["TMPro.FontAssetCreationSettings"] = function (request, data, root) {
  var i1664 = root || request.c( 'TMPro.FontAssetCreationSettings' )
  var i1665 = data
  i1664.sourceFontFileName = i1665[0]
  i1664.sourceFontFileGUID = i1665[1]
  i1664.pointSizeSamplingMode = i1665[2]
  i1664.pointSize = i1665[3]
  i1664.padding = i1665[4]
  i1664.packingMode = i1665[5]
  i1664.atlasWidth = i1665[6]
  i1664.atlasHeight = i1665[7]
  i1664.characterSetSelectionMode = i1665[8]
  i1664.characterSequence = i1665[9]
  i1664.referencedFontAssetGUID = i1665[10]
  i1664.referencedTextAssetGUID = i1665[11]
  i1664.fontStyle = i1665[12]
  i1664.fontStyleModifier = i1665[13]
  i1664.renderMode = i1665[14]
  i1664.includeFontFeatures = !!i1665[15]
  return i1664
}

Deserializers["TMPro.TMP_FontWeightPair"] = function (request, data, root) {
  var i1668 = root || request.c( 'TMPro.TMP_FontWeightPair' )
  var i1669 = data
  request.r(i1669[0], i1669[1], 0, i1668, 'regularTypeface')
  request.r(i1669[2], i1669[3], 0, i1668, 'italicTypeface')
  return i1668
}

Deserializers["TMPro.TMP_SpriteAsset"] = function (request, data, root) {
  var i1670 = root || request.c( 'TMPro.TMP_SpriteAsset' )
  var i1671 = data
  request.r(i1671[0], i1671[1], 0, i1670, 'spriteSheet')
  var i1673 = i1671[2]
  var i1672 = new (System.Collections.Generic.List$1(Bridge.ns('TMPro.TMP_Sprite')))
  for(var i = 0; i < i1673.length; i += 1) {
    i1672.add(request.d('TMPro.TMP_Sprite', i1673[i + 0]));
  }
  i1670.spriteInfoList = i1672
  var i1675 = i1671[3]
  var i1674 = new (System.Collections.Generic.List$1(Bridge.ns('TMPro.TMP_SpriteAsset')))
  for(var i = 0; i < i1675.length; i += 2) {
  request.r(i1675[i + 0], i1675[i + 1], 1, i1674, '')
  }
  i1670.fallbackSpriteAssets = i1674
  i1670.hashCode = i1671[4]
  request.r(i1671[5], i1671[6], 0, i1670, 'material')
  i1670.materialHashCode = i1671[7]
  i1670.m_Version = i1671[8]
  i1670.m_FaceInfo = request.d('UnityEngine.TextCore.FaceInfo', i1671[9], i1670.m_FaceInfo)
  var i1677 = i1671[10]
  var i1676 = new (System.Collections.Generic.List$1(Bridge.ns('TMPro.TMP_SpriteCharacter')))
  for(var i = 0; i < i1677.length; i += 1) {
    i1676.add(request.d('TMPro.TMP_SpriteCharacter', i1677[i + 0]));
  }
  i1670.m_SpriteCharacterTable = i1676
  var i1679 = i1671[11]
  var i1678 = new (System.Collections.Generic.List$1(Bridge.ns('TMPro.TMP_SpriteGlyph')))
  for(var i = 0; i < i1679.length; i += 1) {
    i1678.add(request.d('TMPro.TMP_SpriteGlyph', i1679[i + 0]));
  }
  i1670.m_SpriteGlyphTable = i1678
  return i1670
}

Deserializers["TMPro.TMP_Sprite"] = function (request, data, root) {
  var i1682 = root || request.c( 'TMPro.TMP_Sprite' )
  var i1683 = data
  i1682.name = i1683[0]
  i1682.hashCode = i1683[1]
  i1682.unicode = i1683[2]
  i1682.pivot = new pc.Vec2( i1683[3], i1683[4] )
  request.r(i1683[5], i1683[6], 0, i1682, 'sprite')
  i1682.id = i1683[7]
  i1682.x = i1683[8]
  i1682.y = i1683[9]
  i1682.width = i1683[10]
  i1682.height = i1683[11]
  i1682.xOffset = i1683[12]
  i1682.yOffset = i1683[13]
  i1682.xAdvance = i1683[14]
  i1682.scale = i1683[15]
  return i1682
}

Deserializers["TMPro.TMP_SpriteCharacter"] = function (request, data, root) {
  var i1688 = root || request.c( 'TMPro.TMP_SpriteCharacter' )
  var i1689 = data
  i1688.m_Name = i1689[0]
  i1688.m_HashCode = i1689[1]
  i1688.m_ElementType = i1689[2]
  i1688.m_Unicode = i1689[3]
  i1688.m_GlyphIndex = i1689[4]
  i1688.m_Scale = i1689[5]
  return i1688
}

Deserializers["TMPro.TMP_SpriteGlyph"] = function (request, data, root) {
  var i1692 = root || request.c( 'TMPro.TMP_SpriteGlyph' )
  var i1693 = data
  request.r(i1693[0], i1693[1], 0, i1692, 'sprite')
  i1692.m_Index = i1693[2]
  i1692.m_Metrics = request.d('UnityEngine.TextCore.GlyphMetrics', i1693[3], i1692.m_Metrics)
  i1692.m_GlyphRect = request.d('UnityEngine.TextCore.GlyphRect', i1693[4], i1692.m_GlyphRect)
  i1692.m_Scale = i1693[5]
  i1692.m_AtlasIndex = i1693[6]
  i1692.m_ClassDefinitionType = i1693[7]
  return i1692
}

Deserializers["TMPro.TMP_StyleSheet"] = function (request, data, root) {
  var i1694 = root || request.c( 'TMPro.TMP_StyleSheet' )
  var i1695 = data
  var i1697 = i1695[0]
  var i1696 = new (System.Collections.Generic.List$1(Bridge.ns('TMPro.TMP_Style')))
  for(var i = 0; i < i1697.length; i += 1) {
    i1696.add(request.d('TMPro.TMP_Style', i1697[i + 0]));
  }
  i1694.m_StyleList = i1696
  return i1694
}

Deserializers["TMPro.TMP_Style"] = function (request, data, root) {
  var i1700 = root || request.c( 'TMPro.TMP_Style' )
  var i1701 = data
  i1700.m_Name = i1701[0]
  i1700.m_HashCode = i1701[1]
  i1700.m_OpeningDefinition = i1701[2]
  i1700.m_ClosingDefinition = i1701[3]
  i1700.m_OpeningTagArray = i1701[4]
  i1700.m_ClosingTagArray = i1701[5]
  i1700.m_OpeningTagUnicodeArray = i1701[6]
  i1700.m_ClosingTagUnicodeArray = i1701[7]
  return i1700
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.Resources"] = function (request, data, root) {
  var i1702 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Assets.Resources' )
  var i1703 = data
  var i1705 = i1703[0]
  var i1704 = []
  for(var i = 0; i < i1705.length; i += 1) {
    i1704.push( request.d('Luna.Unity.DTO.UnityEngine.Assets.Resources+File', i1705[i + 0]) );
  }
  i1702.files = i1704
  i1702.componentToPrefabIds = i1703[1]
  return i1702
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.Resources+File"] = function (request, data, root) {
  var i1708 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Assets.Resources+File' )
  var i1709 = data
  i1708.path = i1709[0]
  request.r(i1709[1], i1709[2], 0, i1708, 'unityObject')
  return i1708
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings"] = function (request, data, root) {
  var i1710 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings' )
  var i1711 = data
  var i1713 = i1711[0]
  var i1712 = []
  for(var i = 0; i < i1713.length; i += 1) {
    i1712.push( request.d('Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings+ScriptsExecutionOrder', i1713[i + 0]) );
  }
  i1710.scriptsExecutionOrder = i1712
  var i1715 = i1711[1]
  var i1714 = []
  for(var i = 0; i < i1715.length; i += 1) {
    i1714.push( request.d('Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings+SortingLayer', i1715[i + 0]) );
  }
  i1710.sortingLayers = i1714
  var i1717 = i1711[2]
  var i1716 = []
  for(var i = 0; i < i1717.length; i += 1) {
    i1716.push( request.d('Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings+CullingLayer', i1717[i + 0]) );
  }
  i1710.cullingLayers = i1716
  i1710.timeSettings = request.d('Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings+TimeSettings', i1711[3], i1710.timeSettings)
  i1710.physicsSettings = request.d('Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings+PhysicsSettings', i1711[4], i1710.physicsSettings)
  i1710.physics2DSettings = request.d('Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings+Physics2DSettings', i1711[5], i1710.physics2DSettings)
  i1710.qualitySettings = request.d('Luna.Unity.DTO.UnityEngine.Assets.QualitySettings', i1711[6], i1710.qualitySettings)
  i1710.enableRealtimeShadows = !!i1711[7]
  i1710.enableAutoInstancing = !!i1711[8]
  i1710.enableStaticBatching = !!i1711[9]
  i1710.enableDynamicBatching = !!i1711[10]
  i1710.lightmapEncodingQuality = i1711[11]
  i1710.desiredColorSpace = i1711[12]
  var i1719 = i1711[13]
  var i1718 = []
  for(var i = 0; i < i1719.length; i += 1) {
    i1718.push( i1719[i + 0] );
  }
  i1710.allTags = i1718
  return i1710
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings+ScriptsExecutionOrder"] = function (request, data, root) {
  var i1722 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings+ScriptsExecutionOrder' )
  var i1723 = data
  i1722.name = i1723[0]
  i1722.value = i1723[1]
  return i1722
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings+SortingLayer"] = function (request, data, root) {
  var i1726 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings+SortingLayer' )
  var i1727 = data
  i1726.id = i1727[0]
  i1726.name = i1727[1]
  i1726.value = i1727[2]
  return i1726
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings+CullingLayer"] = function (request, data, root) {
  var i1730 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings+CullingLayer' )
  var i1731 = data
  i1730.id = i1731[0]
  i1730.name = i1731[1]
  return i1730
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings+TimeSettings"] = function (request, data, root) {
  var i1732 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings+TimeSettings' )
  var i1733 = data
  i1732.fixedDeltaTime = i1733[0]
  i1732.maximumDeltaTime = i1733[1]
  i1732.timeScale = i1733[2]
  i1732.maximumParticleTimestep = i1733[3]
  return i1732
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings+PhysicsSettings"] = function (request, data, root) {
  var i1734 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings+PhysicsSettings' )
  var i1735 = data
  i1734.gravity = new pc.Vec3( i1735[0], i1735[1], i1735[2] )
  i1734.defaultSolverIterations = i1735[3]
  i1734.bounceThreshold = i1735[4]
  i1734.autoSyncTransforms = !!i1735[5]
  i1734.autoSimulation = !!i1735[6]
  var i1737 = i1735[7]
  var i1736 = []
  for(var i = 0; i < i1737.length; i += 1) {
    i1736.push( request.d('Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings+PhysicsSettings+CollisionMask', i1737[i + 0]) );
  }
  i1734.collisionMatrix = i1736
  return i1734
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings+PhysicsSettings+CollisionMask"] = function (request, data, root) {
  var i1740 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings+PhysicsSettings+CollisionMask' )
  var i1741 = data
  i1740.enabled = !!i1741[0]
  i1740.layerId = i1741[1]
  i1740.otherLayerId = i1741[2]
  return i1740
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings+Physics2DSettings"] = function (request, data, root) {
  var i1742 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings+Physics2DSettings' )
  var i1743 = data
  request.r(i1743[0], i1743[1], 0, i1742, 'material')
  i1742.gravity = new pc.Vec2( i1743[2], i1743[3] )
  i1742.positionIterations = i1743[4]
  i1742.velocityIterations = i1743[5]
  i1742.velocityThreshold = i1743[6]
  i1742.maxLinearCorrection = i1743[7]
  i1742.maxAngularCorrection = i1743[8]
  i1742.maxTranslationSpeed = i1743[9]
  i1742.maxRotationSpeed = i1743[10]
  i1742.baumgarteScale = i1743[11]
  i1742.baumgarteTOIScale = i1743[12]
  i1742.timeToSleep = i1743[13]
  i1742.linearSleepTolerance = i1743[14]
  i1742.angularSleepTolerance = i1743[15]
  i1742.defaultContactOffset = i1743[16]
  i1742.autoSimulation = !!i1743[17]
  i1742.queriesHitTriggers = !!i1743[18]
  i1742.queriesStartInColliders = !!i1743[19]
  i1742.callbacksOnDisable = !!i1743[20]
  i1742.reuseCollisionCallbacks = !!i1743[21]
  i1742.autoSyncTransforms = !!i1743[22]
  var i1745 = i1743[23]
  var i1744 = []
  for(var i = 0; i < i1745.length; i += 1) {
    i1744.push( request.d('Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings+Physics2DSettings+CollisionMask', i1745[i + 0]) );
  }
  i1742.collisionMatrix = i1744
  return i1742
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings+Physics2DSettings+CollisionMask"] = function (request, data, root) {
  var i1748 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings+Physics2DSettings+CollisionMask' )
  var i1749 = data
  i1748.enabled = !!i1749[0]
  i1748.layerId = i1749[1]
  i1748.otherLayerId = i1749[2]
  return i1748
}

Deserializers["Luna.Unity.DTO.UnityEngine.Assets.QualitySettings"] = function (request, data, root) {
  var i1750 = root || request.c( 'Luna.Unity.DTO.UnityEngine.Assets.QualitySettings' )
  var i1751 = data
  var i1753 = i1751[0]
  var i1752 = []
  for(var i = 0; i < i1753.length; i += 1) {
    i1752.push( request.d('Luna.Unity.DTO.UnityEngine.Assets.QualitySettings', i1753[i + 0]) );
  }
  i1750.qualityLevels = i1752
  var i1755 = i1751[1]
  var i1754 = []
  for(var i = 0; i < i1755.length; i += 1) {
    i1754.push( i1755[i + 0] );
  }
  i1750.names = i1754
  i1750.shadows = i1751[2]
  i1750.anisotropicFiltering = i1751[3]
  i1750.antiAliasing = i1751[4]
  i1750.lodBias = i1751[5]
  i1750.shadowCascades = i1751[6]
  i1750.shadowDistance = i1751[7]
  i1750.shadowmaskMode = i1751[8]
  i1750.shadowProjection = i1751[9]
  i1750.shadowResolution = i1751[10]
  i1750.softParticles = !!i1751[11]
  i1750.softVegetation = !!i1751[12]
  i1750.activeColorSpace = i1751[13]
  i1750.desiredColorSpace = i1751[14]
  i1750.masterTextureLimit = i1751[15]
  i1750.maxQueuedFrames = i1751[16]
  i1750.particleRaycastBudget = i1751[17]
  i1750.pixelLightCount = i1751[18]
  i1750.realtimeReflectionProbes = !!i1751[19]
  i1750.shadowCascade2Split = i1751[20]
  i1750.shadowCascade4Split = new pc.Vec3( i1751[21], i1751[22], i1751[23] )
  i1750.streamingMipmapsActive = !!i1751[24]
  i1750.vSyncCount = i1751[25]
  i1750.asyncUploadBufferSize = i1751[26]
  i1750.asyncUploadTimeSlice = i1751[27]
  i1750.billboardsFaceCameraPosition = !!i1751[28]
  i1750.shadowNearPlaneOffset = i1751[29]
  i1750.streamingMipmapsMemoryBudget = i1751[30]
  i1750.maximumLODLevel = i1751[31]
  i1750.streamingMipmapsAddAllCameras = !!i1751[32]
  i1750.streamingMipmapsMaxLevelReduction = i1751[33]
  i1750.streamingMipmapsRenderersPerFrame = i1751[34]
  i1750.resolutionScalingFixedDPIFactor = i1751[35]
  i1750.streamingMipmapsMaxFileIORequests = i1751[36]
  i1750.currentQualityLevel = i1751[37]
  return i1750
}

Deserializers["TMPro.GlyphValueRecord_Legacy"] = function (request, data, root) {
  var i1758 = root || request.c( 'TMPro.GlyphValueRecord_Legacy' )
  var i1759 = data
  i1758.xPlacement = i1759[0]
  i1758.yPlacement = i1759[1]
  i1758.xAdvance = i1759[2]
  i1758.yAdvance = i1759[3]
  return i1758
}

Deserializers.fields = {"Luna.Unity.DTO.UnityEngine.Textures.Texture2D":{"name":0,"width":1,"height":2,"mipmapCount":3,"anisoLevel":4,"filterMode":5,"hdr":6,"format":7,"wrapMode":8,"alphaIsTransparency":9,"alphaSource":10,"graphicsFormat":11,"sRGBTexture":12,"desiredColorSpace":13,"wrapU":14,"wrapV":15},"Luna.Unity.DTO.UnityEngine.Assets.Material":{"name":0,"shader":1,"renderQueue":3,"enableInstancing":4,"floatParameters":5,"colorParameters":6,"vectorParameters":7,"textureParameters":8,"materialFlags":9},"Luna.Unity.DTO.UnityEngine.Assets.Material+FloatParameter":{"name":0,"value":1},"Luna.Unity.DTO.UnityEngine.Assets.Material+ColorParameter":{"name":0,"value":1},"Luna.Unity.DTO.UnityEngine.Assets.Material+VectorParameter":{"name":0,"value":1},"Luna.Unity.DTO.UnityEngine.Assets.Material+TextureParameter":{"name":0,"value":1},"Luna.Unity.DTO.UnityEngine.Assets.Material+MaterialFlag":{"name":0,"enabled":1},"Luna.Unity.DTO.UnityEngine.Scene.Scene":{"name":0,"index":1,"startup":2},"Luna.Unity.DTO.UnityEngine.Components.Camera":{"aspect":0,"orthographic":1,"orthographicSize":2,"backgroundColor":3,"nearClipPlane":7,"farClipPlane":8,"fieldOfView":9,"depth":10,"clearFlags":11,"cullingMask":12,"rect":13,"targetTexture":14,"usePhysicalProperties":16,"focalLength":17,"sensorSize":18,"lensShift":20,"gateFit":22,"commandBufferCount":23,"cameraType":24,"enabled":25},"Luna.Unity.DTO.UnityEngine.Scene.GameObject":{"name":0,"tagId":1,"enabled":2,"isStatic":3,"layer":4},"Luna.Unity.DTO.UnityEngine.Components.RectTransform":{"pivot":0,"anchorMin":2,"anchorMax":4,"sizeDelta":6,"anchoredPosition3D":8,"rotation":11,"scale":15},"Luna.Unity.DTO.UnityEngine.Components.Canvas":{"planeDistance":0,"referencePixelsPerUnit":1,"isFallbackOverlay":2,"renderMode":3,"renderOrder":4,"sortingLayerName":5,"sortingOrder":6,"scaleFactor":7,"worldCamera":8,"overrideSorting":10,"pixelPerfect":11,"targetDisplay":12,"overridePixelPerfect":13,"enabled":14},"Luna.Unity.DTO.UnityEngine.Components.CanvasRenderer":{"cullTransparentMesh":0},"Luna.Unity.DTO.UnityEngine.Assets.RenderSettings":{"ambientIntensity":0,"reflectionIntensity":1,"ambientMode":2,"ambientLight":3,"ambientSkyColor":7,"ambientGroundColor":11,"ambientEquatorColor":15,"fogColor":19,"fogEndDistance":23,"fogStartDistance":24,"fogDensity":25,"fog":26,"skybox":27,"fogMode":29,"lightmaps":30,"lightProbes":31,"lightmapsMode":32,"mixedBakeMode":33,"environmentLightingMode":34,"ambientProbe":35,"referenceAmbientProbe":36,"useReferenceAmbientProbe":37,"customReflection":38,"defaultReflection":40,"defaultReflectionMode":42,"defaultReflectionResolution":43,"sunLightObjectId":44,"pixelLightCount":45,"defaultReflectionHDR":46,"hasLightDataAsset":47,"hasManualGenerate":48},"Luna.Unity.DTO.UnityEngine.Assets.RenderSettings+Lightmap":{"lightmapColor":0,"lightmapDirection":2,"shadowMask":4},"Luna.Unity.DTO.UnityEngine.Assets.RenderSettings+LightProbes":{"bakedProbes":0,"positions":1,"hullRays":2,"tetrahedra":3,"neighbours":4,"matrices":5},"Luna.Unity.DTO.UnityEngine.Assets.Shader":{"ShaderCompilationErrors":0,"name":1,"guid":2,"shaderDefinedKeywords":3,"passes":4,"usePasses":5,"defaultParameterValues":6,"unityFallbackShader":7,"readDepth":9,"hasDepthOnlyPass":10,"isCreatedByShaderGraph":11,"disableBatching":12,"compiled":13},"Luna.Unity.DTO.UnityEngine.Assets.Shader+ShaderCompilationError":{"shaderName":0,"errorMessage":1},"Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass":{"id":0,"subShaderIndex":1,"name":2,"passType":3,"grabPassTextureName":4,"usePass":5,"zTest":6,"zWrite":7,"culling":8,"blending":9,"alphaBlending":10,"colorWriteMask":11,"offsetUnits":12,"offsetFactor":13,"stencilRef":14,"stencilReadMask":15,"stencilWriteMask":16,"stencilOp":17,"stencilOpFront":18,"stencilOpBack":19,"tags":20,"passDefinedKeywords":21,"passDefinedKeywordGroups":22,"variants":23,"excludedVariants":24,"hasDepthReader":25},"Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+Value":{"val":0,"name":1},"Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+Blending":{"src":0,"dst":1,"op":2},"Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+StencilOp":{"pass":0,"fail":1,"zFail":2,"comp":3},"Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+Tag":{"name":0,"value":1},"Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+KeywordGroup":{"keywords":0,"hasDiscard":1},"Luna.Unity.DTO.UnityEngine.Assets.Shader+Pass+Variant":{"passId":0,"subShaderIndex":1,"keywords":2,"vertexProgram":3,"fragmentProgram":4,"exportedForWebGl2":5,"readDepth":6},"Luna.Unity.DTO.UnityEngine.Assets.Shader+UsePass":{"shader":0,"pass":2},"Luna.Unity.DTO.UnityEngine.Assets.Shader+DefaultParameterValue":{"name":0,"type":1,"value":2,"textureValue":6,"shaderPropertyFlag":7},"Luna.Unity.DTO.UnityEngine.Textures.Sprite":{"name":0,"texture":1,"aabb":3,"vertices":4,"triangles":5,"textureRect":6,"packedRect":10,"border":14,"transparency":18,"bounds":19,"pixelsPerUnit":20,"textureWidth":21,"textureHeight":22,"nativeSize":23,"pivot":25,"textureRectOffset":27},"Luna.Unity.DTO.UnityEngine.Assets.AudioClip":{"name":0},"Luna.Unity.DTO.UnityEngine.Assets.Font":{"name":0,"ascent":1,"originalLineHeight":2,"fontSize":3,"characterInfo":4,"texture":5,"originalFontSize":7},"Luna.Unity.DTO.UnityEngine.Assets.Font+CharacterInfo":{"index":0,"advance":1,"bearing":2,"glyphWidth":3,"glyphHeight":4,"minX":5,"maxX":6,"minY":7,"maxY":8,"uvBottomLeftX":9,"uvBottomLeftY":10,"uvBottomRightX":11,"uvBottomRightY":12,"uvTopLeftX":13,"uvTopLeftY":14,"uvTopRightX":15,"uvTopRightY":16},"Luna.Unity.DTO.UnityEngine.Assets.TextAsset":{"name":0,"bytes64":1,"data":2},"Luna.Unity.DTO.UnityEngine.Assets.Resources":{"files":0,"componentToPrefabIds":1},"Luna.Unity.DTO.UnityEngine.Assets.Resources+File":{"path":0,"unityObject":1},"Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings":{"scriptsExecutionOrder":0,"sortingLayers":1,"cullingLayers":2,"timeSettings":3,"physicsSettings":4,"physics2DSettings":5,"qualitySettings":6,"enableRealtimeShadows":7,"enableAutoInstancing":8,"enableStaticBatching":9,"enableDynamicBatching":10,"lightmapEncodingQuality":11,"desiredColorSpace":12,"allTags":13},"Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings+ScriptsExecutionOrder":{"name":0,"value":1},"Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings+SortingLayer":{"id":0,"name":1,"value":2},"Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings+CullingLayer":{"id":0,"name":1},"Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings+TimeSettings":{"fixedDeltaTime":0,"maximumDeltaTime":1,"timeScale":2,"maximumParticleTimestep":3},"Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings+PhysicsSettings":{"gravity":0,"defaultSolverIterations":3,"bounceThreshold":4,"autoSyncTransforms":5,"autoSimulation":6,"collisionMatrix":7},"Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings+PhysicsSettings+CollisionMask":{"enabled":0,"layerId":1,"otherLayerId":2},"Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings+Physics2DSettings":{"material":0,"gravity":2,"positionIterations":4,"velocityIterations":5,"velocityThreshold":6,"maxLinearCorrection":7,"maxAngularCorrection":8,"maxTranslationSpeed":9,"maxRotationSpeed":10,"baumgarteScale":11,"baumgarteTOIScale":12,"timeToSleep":13,"linearSleepTolerance":14,"angularSleepTolerance":15,"defaultContactOffset":16,"autoSimulation":17,"queriesHitTriggers":18,"queriesStartInColliders":19,"callbacksOnDisable":20,"reuseCollisionCallbacks":21,"autoSyncTransforms":22,"collisionMatrix":23},"Luna.Unity.DTO.UnityEngine.Assets.ProjectSettings+Physics2DSettings+CollisionMask":{"enabled":0,"layerId":1,"otherLayerId":2},"Luna.Unity.DTO.UnityEngine.Assets.QualitySettings":{"qualityLevels":0,"names":1,"shadows":2,"anisotropicFiltering":3,"antiAliasing":4,"lodBias":5,"shadowCascades":6,"shadowDistance":7,"shadowmaskMode":8,"shadowProjection":9,"shadowResolution":10,"softParticles":11,"softVegetation":12,"activeColorSpace":13,"desiredColorSpace":14,"masterTextureLimit":15,"maxQueuedFrames":16,"particleRaycastBudget":17,"pixelLightCount":18,"realtimeReflectionProbes":19,"shadowCascade2Split":20,"shadowCascade4Split":21,"streamingMipmapsActive":24,"vSyncCount":25,"asyncUploadBufferSize":26,"asyncUploadTimeSlice":27,"billboardsFaceCameraPosition":28,"shadowNearPlaneOffset":29,"streamingMipmapsMemoryBudget":30,"maximumLODLevel":31,"streamingMipmapsAddAllCameras":32,"streamingMipmapsMaxLevelReduction":33,"streamingMipmapsRenderersPerFrame":34,"resolutionScalingFixedDPIFactor":35,"streamingMipmapsMaxFileIORequests":36,"currentQualityLevel":37}}

Deserializers.requiredComponents = {"39":[40],"41":[40],"42":[40],"43":[40],"44":[40],"45":[40],"46":[47],"48":[2],"49":[50],"51":[50],"52":[50],"53":[50],"54":[50],"55":[50],"56":[50],"57":[58],"59":[58],"60":[58],"61":[58],"62":[58],"63":[58],"64":[58],"65":[58],"66":[58],"67":[58],"68":[58],"69":[58],"70":[58],"71":[2],"72":[73],"74":[75],"76":[75],"19":[9],"77":[10],"78":[79],"80":[79],"81":[82],"12":[22,9],"13":[22,9],"24":[22,9],"83":[84],"85":[86],"87":[84],"88":[9],"89":[9],"21":[19],"10":[22,9],"90":[9],"91":[19],"92":[9],"93":[9],"94":[9],"95":[9],"96":[9],"97":[9],"98":[9],"99":[9],"100":[9],"101":[22,9],"102":[9],"103":[9],"104":[9],"105":[9],"11":[22,9],"106":[9],"107":[27],"108":[27],"28":[27],"109":[27],"110":[2],"111":[2],"112":[113],"114":[2],"115":[9],"79":[116,73],"117":[22,9],"118":[119,116,73],"120":[116,73],"121":[73,116],"122":[50],"123":[58],"124":[125],"126":[127],"128":[9,22],"129":[9],"130":[73,9],"82":[9,22],"131":[9],"132":[22,9],"133":[73],"134":[22,9],"135":[9],"136":[84]}

Deserializers.types = ["UnityEngine.Shader","UnityEngine.Texture2D","UnityEngine.Camera","UnityEngine.AudioListener","UnityEngine.MonoBehaviour","ChristmasBlockBlast.GameFlowController","ChristmasBlockBlast.ChristmasBlockBlastConfig","ChristmasBlockBlast.ChristmasAssetCatalog","ChristmasBlockBlast.GameUIController","UnityEngine.RectTransform","UnityEngine.UI.Image","UnityEngine.UI.Text","ChristmasBlockBlast.ClearHintGraphic","ChristmasBlockBlast.GuideOutlineGraphic","UnityEngine.Font","ChristmasBlockBlast.AudioController","ChristmasBlockBlast.VFXController","ChristmasBlockBlast.SnowController","ChristmasBlockBlast.ResponsiveLayoutController","UnityEngine.Canvas","UnityEngine.EventSystems.UIBehaviour","UnityEngine.UI.GraphicRaycaster","UnityEngine.CanvasRenderer","UnityEngine.Sprite","ChristmasBlockBlast.RoundedRectGraphic","ChristmasBlockBlast.PieceDragController","UnityEngine.UI.Button","UnityEngine.EventSystems.EventSystem","UnityEngine.EventSystems.StandaloneInputModule","UnityEngine.AudioClip","Spine.Unity.SkeletonDataAsset","UnityEngine.Material","Spine.Unity.SpineAtlasAsset","UnityEngine.TextAsset","DG.Tweening.Core.DOTweenSettings","TMPro.TMP_Settings","TMPro.TMP_FontAsset","TMPro.TMP_SpriteAsset","TMPro.TMP_StyleSheet","UnityEngine.AudioLowPassFilter","UnityEngine.AudioBehaviour","UnityEngine.AudioHighPassFilter","UnityEngine.AudioReverbFilter","UnityEngine.AudioDistortionFilter","UnityEngine.AudioEchoFilter","UnityEngine.AudioChorusFilter","UnityEngine.Cloth","UnityEngine.SkinnedMeshRenderer","UnityEngine.FlareLayer","UnityEngine.ConstantForce","UnityEngine.Rigidbody","UnityEngine.Joint","UnityEngine.HingeJoint","UnityEngine.SpringJoint","UnityEngine.FixedJoint","UnityEngine.CharacterJoint","UnityEngine.ConfigurableJoint","UnityEngine.CompositeCollider2D","UnityEngine.Rigidbody2D","UnityEngine.Joint2D","UnityEngine.AnchoredJoint2D","UnityEngine.SpringJoint2D","UnityEngine.DistanceJoint2D","UnityEngine.FrictionJoint2D","UnityEngine.HingeJoint2D","UnityEngine.RelativeJoint2D","UnityEngine.SliderJoint2D","UnityEngine.TargetJoint2D","UnityEngine.FixedJoint2D","UnityEngine.WheelJoint2D","UnityEngine.ConstantForce2D","UnityEngine.StreamingController","UnityEngine.TextMesh","UnityEngine.MeshRenderer","UnityEngine.Tilemaps.TilemapRenderer","UnityEngine.Tilemaps.Tilemap","UnityEngine.Tilemaps.TilemapCollider2D","BlurPanel","MechanicPuzzle.Preview.MechanicSpineEffectAdapter","Spine.Unity.SkeletonAnimation","MechanicPuzzle.Preview.MechanicSpinePlayer","BlockPuzzle.Views.StepCountDisplay","TMPro.TextMeshProUGUI","Unity.VisualScripting.SceneVariables","Unity.VisualScripting.Variables","UnityEngine.U2D.Animation.SpriteSkin","UnityEngine.SpriteRenderer","Unity.VisualScripting.ScriptMachine","UnityEngine.UI.Dropdown","UnityEngine.UI.Graphic","UnityEngine.UI.AspectRatioFitter","UnityEngine.UI.CanvasScaler","UnityEngine.UI.ContentSizeFitter","UnityEngine.UI.GridLayoutGroup","UnityEngine.UI.HorizontalLayoutGroup","UnityEngine.UI.HorizontalOrVerticalLayoutGroup","UnityEngine.UI.LayoutElement","UnityEngine.UI.LayoutGroup","UnityEngine.UI.VerticalLayoutGroup","UnityEngine.UI.Mask","UnityEngine.UI.MaskableGraphic","UnityEngine.UI.RawImage","UnityEngine.UI.RectMask2D","UnityEngine.UI.Scrollbar","UnityEngine.UI.ScrollRect","UnityEngine.UI.Slider","UnityEngine.UI.Toggle","UnityEngine.EventSystems.BaseInputModule","UnityEngine.EventSystems.PointerInputModule","UnityEngine.EventSystems.TouchInputModule","UnityEngine.EventSystems.Physics2DRaycaster","UnityEngine.EventSystems.PhysicsRaycaster","UnityEngine.U2D.SpriteShapeController","UnityEngine.U2D.SpriteShapeRenderer","UnityEngine.U2D.PixelPerfectCamera","Spine.Unity.BoneFollowerGraphic","UnityEngine.MeshFilter","Spine.Unity.SkeletonGraphic","Spine.Unity.SkeletonMecanim","UnityEngine.Animator","Spine.Unity.SkeletonRenderer","Spine.Unity.SkeletonPartsRenderer","Spine.Unity.FollowLocationRigidbody","Spine.Unity.FollowLocationRigidbody2D","Spine.Unity.SkeletonUtility","Spine.Unity.ISkeletonAnimation","Spine.Unity.SkeletonUtilityConstraint","Spine.Unity.SkeletonUtilityBone","Coffee.UIExtensions.UIParticle","TMPro.TextContainer","TMPro.TextMeshPro","TMPro.TMP_Dropdown","TMPro.TMP_SelectionCaret","TMPro.TMP_SubMesh","TMPro.TMP_SubMeshUI","TMPro.TMP_Text","Unity.VisualScripting.StateMachine"]

Deserializers.unityVersion = "2022.3.62f2";

Deserializers.productName = "Puzzle Editor";

Deserializers.lunaInitializationTime = "11/30/2026 02:35:21";

Deserializers.lunaDaysRunning = "1.0";

Deserializers.lunaVersion = "7.1.0";

Deserializers.lunaSHA = "cf93782349542fe0b84ad13951a26809f8419628";

Deserializers.creativeName = "newjump_3";

Deserializers.lunaAppID = "0";

Deserializers.projectId = "a794283d10c216c45816899b41084ad8";

Deserializers.packagesInfo = "com.unity.nuget.newtonsoft-json: 3.2.1\ncom.unity.textmeshpro: 3.0.6\ncom.unity.ugui: 1.0.0";

Deserializers.externalJsLibraries = "";

Deserializers.androidLink = ( typeof window !== "undefined")&&window.$environment.packageConfig.androidLink?window.$environment.packageConfig.androidLink:'Empty';

Deserializers.iosLink = ( typeof window !== "undefined")&&window.$environment.packageConfig.iosLink?window.$environment.packageConfig.iosLink:'Empty';

Deserializers.base64Enabled = "True";

Deserializers.minifyEnabled = "True";

Deserializers.isForceUncompressed = "False";

Deserializers.isAntiAliasingEnabled = "False";

Deserializers.isRuntimeAnalysisEnabledForCode = "True";

Deserializers.runtimeAnalysisExcludedClassesCount = "1968";

Deserializers.runtimeAnalysisExcludedMethodsCount = "6252";

Deserializers.runtimeAnalysisExcludedModules = "physics3d, physics2d";

Deserializers.isRuntimeAnalysisEnabledForShaders = "True";

Deserializers.isRealtimeShadowsEnabled = "True";

Deserializers.isReferenceAmbientProbeBaked = "True";

Deserializers.isLunaCompilerV2Used = "True";

Deserializers.companyName = "DefaultCompany";

Deserializers.buildPlatform = "StandaloneWindows64";

Deserializers.applicationIdentifier = "com.DefaultCompany.2DProject";

Deserializers.disableAntiAliasing = true;

Deserializers.graphicsConstraint = 28;

Deserializers.linearColorSpace = true;

Deserializers.buildID = "52483f0e-e481-481c-9d5e-70f7655739cb";

Deserializers.runtimeInitializeOnLoadInfos = [[["UnityEngine","Experimental","Rendering","ScriptableRuntimeReflectionSystemSettings","ScriptingDirtyReflectionSystemInstance"]],[["DG","Tweening","DOTween","RuntimeOnLoad"],["Coffee","UIParticleInternal","UIExtraCallbacks","InitializeOnLoad"],["Unity","VisualScripting","RuntimeVSUsageUtility","RuntimeInitializeOnLoadBeforeSceneLoad"]],[["$BurstDirectCallInitializer","Initialize"],["$BurstDirectCallInitializer","Initialize"],["$BurstDirectCallInitializer","Initialize"],["$BurstDirectCallInitializer","Initialize"],["$BurstDirectCallInitializer","Initialize"],["$BurstDirectCallInitializer","Initialize"],["$BurstDirectCallInitializer","Initialize"]],[],[["Coffee","UIParticleInternal","MaterialRepository","Clear"],["Coffee","UIParticleInternal","FrameCache","Clear"],["Spine","Unity","AttachmentTools","AtlasUtilities","Init"]]];

Deserializers.typeNameToIdMap = function(){ var i = 0; return Deserializers.types.reduce( function( res, item ) { res[ item ] = i++; return res; }, {} ) }()

