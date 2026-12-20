EXTERN gl_fwd:QWORD
.CODE
GlmfBeginGlsBlock PROC
    jmp qword ptr [gl_fwd + 0]
GlmfBeginGlsBlock ENDP
GlmfCloseMetaFile PROC
    jmp qword ptr [gl_fwd + 8]
GlmfCloseMetaFile ENDP
GlmfEndGlsBlock PROC
    jmp qword ptr [gl_fwd + 16]
GlmfEndGlsBlock ENDP
GlmfEndPlayback PROC
    jmp qword ptr [gl_fwd + 24]
GlmfEndPlayback ENDP
GlmfInitPlayback PROC
    jmp qword ptr [gl_fwd + 32]
GlmfInitPlayback ENDP
GlmfPlayGlsRecord PROC
    jmp qword ptr [gl_fwd + 40]
GlmfPlayGlsRecord ENDP
glAccum PROC
    jmp qword ptr [gl_fwd + 48]
glAccum ENDP
glAlphaFunc PROC
    jmp qword ptr [gl_fwd + 56]
glAlphaFunc ENDP
glAreTexturesResident PROC
    jmp qword ptr [gl_fwd + 64]
glAreTexturesResident ENDP
glArrayElement PROC
    jmp qword ptr [gl_fwd + 72]
glArrayElement ENDP
glBegin PROC
    jmp qword ptr [gl_fwd + 80]
glBegin ENDP
glBindTexture PROC
    jmp qword ptr [gl_fwd + 88]
glBindTexture ENDP
glBitmap PROC
    jmp qword ptr [gl_fwd + 96]
glBitmap ENDP
glBlendFunc PROC
    jmp qword ptr [gl_fwd + 104]
glBlendFunc ENDP
glCallList PROC
    jmp qword ptr [gl_fwd + 112]
glCallList ENDP
glCallLists PROC
    jmp qword ptr [gl_fwd + 120]
glCallLists ENDP
glClear PROC
    jmp qword ptr [gl_fwd + 128]
glClear ENDP
glClearAccum PROC
    jmp qword ptr [gl_fwd + 136]
glClearAccum ENDP
glClearColor PROC
    jmp qword ptr [gl_fwd + 144]
glClearColor ENDP
glClearDepth PROC
    jmp qword ptr [gl_fwd + 152]
glClearDepth ENDP
glClearIndex PROC
    jmp qword ptr [gl_fwd + 160]
glClearIndex ENDP
glClearStencil PROC
    jmp qword ptr [gl_fwd + 168]
glClearStencil ENDP
glClipPlane PROC
    jmp qword ptr [gl_fwd + 176]
glClipPlane ENDP
glColor3b PROC
    jmp qword ptr [gl_fwd + 184]
glColor3b ENDP
glColor3bv PROC
    jmp qword ptr [gl_fwd + 192]
glColor3bv ENDP
glColor3d PROC
    jmp qword ptr [gl_fwd + 200]
glColor3d ENDP
glColor3dv PROC
    jmp qword ptr [gl_fwd + 208]
glColor3dv ENDP
glColor3f PROC
    jmp qword ptr [gl_fwd + 216]
glColor3f ENDP
glColor3fv PROC
    jmp qword ptr [gl_fwd + 224]
glColor3fv ENDP
glColor3i PROC
    jmp qword ptr [gl_fwd + 232]
glColor3i ENDP
glColor3iv PROC
    jmp qword ptr [gl_fwd + 240]
glColor3iv ENDP
glColor3s PROC
    jmp qword ptr [gl_fwd + 248]
glColor3s ENDP
glColor3sv PROC
    jmp qword ptr [gl_fwd + 256]
glColor3sv ENDP
glColor3ub PROC
    jmp qword ptr [gl_fwd + 264]
glColor3ub ENDP
glColor3ubv PROC
    jmp qword ptr [gl_fwd + 272]
glColor3ubv ENDP
glColor3ui PROC
    jmp qword ptr [gl_fwd + 280]
glColor3ui ENDP
glColor3uiv PROC
    jmp qword ptr [gl_fwd + 288]
glColor3uiv ENDP
glColor3us PROC
    jmp qword ptr [gl_fwd + 296]
glColor3us ENDP
glColor3usv PROC
    jmp qword ptr [gl_fwd + 304]
glColor3usv ENDP
glColor4b PROC
    jmp qword ptr [gl_fwd + 312]
glColor4b ENDP
glColor4bv PROC
    jmp qword ptr [gl_fwd + 320]
glColor4bv ENDP
glColor4d PROC
    jmp qword ptr [gl_fwd + 328]
glColor4d ENDP
glColor4dv PROC
    jmp qword ptr [gl_fwd + 336]
glColor4dv ENDP
glColor4f PROC
    jmp qword ptr [gl_fwd + 344]
glColor4f ENDP
glColor4fv PROC
    jmp qword ptr [gl_fwd + 352]
glColor4fv ENDP
glColor4i PROC
    jmp qword ptr [gl_fwd + 360]
glColor4i ENDP
glColor4iv PROC
    jmp qword ptr [gl_fwd + 368]
glColor4iv ENDP
glColor4s PROC
    jmp qword ptr [gl_fwd + 376]
glColor4s ENDP
glColor4sv PROC
    jmp qword ptr [gl_fwd + 384]
glColor4sv ENDP
glColor4ub PROC
    jmp qword ptr [gl_fwd + 392]
glColor4ub ENDP
glColor4ubv PROC
    jmp qword ptr [gl_fwd + 400]
glColor4ubv ENDP
glColor4ui PROC
    jmp qword ptr [gl_fwd + 408]
glColor4ui ENDP
glColor4uiv PROC
    jmp qword ptr [gl_fwd + 416]
glColor4uiv ENDP
glColor4us PROC
    jmp qword ptr [gl_fwd + 424]
glColor4us ENDP
glColor4usv PROC
    jmp qword ptr [gl_fwd + 432]
glColor4usv ENDP
glColorMask PROC
    jmp qword ptr [gl_fwd + 440]
glColorMask ENDP
glColorMaterial PROC
    jmp qword ptr [gl_fwd + 448]
glColorMaterial ENDP
glColorPointer PROC
    jmp qword ptr [gl_fwd + 456]
glColorPointer ENDP
glCopyPixels PROC
    jmp qword ptr [gl_fwd + 464]
glCopyPixels ENDP
glCopyTexImage1D PROC
    jmp qword ptr [gl_fwd + 472]
glCopyTexImage1D ENDP
glCopyTexImage2D PROC
    jmp qword ptr [gl_fwd + 480]
glCopyTexImage2D ENDP
glCopyTexSubImage1D PROC
    jmp qword ptr [gl_fwd + 488]
glCopyTexSubImage1D ENDP
glCopyTexSubImage2D PROC
    jmp qword ptr [gl_fwd + 496]
glCopyTexSubImage2D ENDP
glCullFace PROC
    jmp qword ptr [gl_fwd + 504]
glCullFace ENDP
glDebugEntry PROC
    jmp qword ptr [gl_fwd + 512]
glDebugEntry ENDP
glDeleteLists PROC
    jmp qword ptr [gl_fwd + 520]
glDeleteLists ENDP
glDeleteTextures PROC
    jmp qword ptr [gl_fwd + 528]
glDeleteTextures ENDP
glDepthFunc PROC
    jmp qword ptr [gl_fwd + 536]
glDepthFunc ENDP
glDepthMask PROC
    jmp qword ptr [gl_fwd + 544]
glDepthMask ENDP
glDepthRange PROC
    jmp qword ptr [gl_fwd + 552]
glDepthRange ENDP
glDisable PROC
    jmp qword ptr [gl_fwd + 560]
glDisable ENDP
glDisableClientState PROC
    jmp qword ptr [gl_fwd + 568]
glDisableClientState ENDP
glDrawArrays PROC
    jmp qword ptr [gl_fwd + 576]
glDrawArrays ENDP
glDrawBuffer PROC
    jmp qword ptr [gl_fwd + 584]
glDrawBuffer ENDP
glDrawElements PROC
    jmp qword ptr [gl_fwd + 592]
glDrawElements ENDP
glDrawPixels PROC
    jmp qword ptr [gl_fwd + 600]
glDrawPixels ENDP
glEdgeFlag PROC
    jmp qword ptr [gl_fwd + 608]
glEdgeFlag ENDP
glEdgeFlagPointer PROC
    jmp qword ptr [gl_fwd + 616]
glEdgeFlagPointer ENDP
glEdgeFlagv PROC
    jmp qword ptr [gl_fwd + 624]
glEdgeFlagv ENDP
glEnable PROC
    jmp qword ptr [gl_fwd + 632]
glEnable ENDP
glEnableClientState PROC
    jmp qword ptr [gl_fwd + 640]
glEnableClientState ENDP
glEnd PROC
    jmp qword ptr [gl_fwd + 648]
glEnd ENDP
glEndList PROC
    jmp qword ptr [gl_fwd + 656]
glEndList ENDP
glEvalCoord1d PROC
    jmp qword ptr [gl_fwd + 664]
glEvalCoord1d ENDP
glEvalCoord1dv PROC
    jmp qword ptr [gl_fwd + 672]
glEvalCoord1dv ENDP
glEvalCoord1f PROC
    jmp qword ptr [gl_fwd + 680]
glEvalCoord1f ENDP
glEvalCoord1fv PROC
    jmp qword ptr [gl_fwd + 688]
glEvalCoord1fv ENDP
glEvalCoord2d PROC
    jmp qword ptr [gl_fwd + 696]
glEvalCoord2d ENDP
glEvalCoord2dv PROC
    jmp qword ptr [gl_fwd + 704]
glEvalCoord2dv ENDP
glEvalCoord2f PROC
    jmp qword ptr [gl_fwd + 712]
glEvalCoord2f ENDP
glEvalCoord2fv PROC
    jmp qword ptr [gl_fwd + 720]
glEvalCoord2fv ENDP
glEvalMesh1 PROC
    jmp qword ptr [gl_fwd + 728]
glEvalMesh1 ENDP
glEvalMesh2 PROC
    jmp qword ptr [gl_fwd + 736]
glEvalMesh2 ENDP
glEvalPoint1 PROC
    jmp qword ptr [gl_fwd + 744]
glEvalPoint1 ENDP
glEvalPoint2 PROC
    jmp qword ptr [gl_fwd + 752]
glEvalPoint2 ENDP
glFeedbackBuffer PROC
    jmp qword ptr [gl_fwd + 760]
glFeedbackBuffer ENDP
glFinish PROC
    jmp qword ptr [gl_fwd + 768]
glFinish ENDP
glFlush PROC
    jmp qword ptr [gl_fwd + 776]
glFlush ENDP
glFogf PROC
    jmp qword ptr [gl_fwd + 784]
glFogf ENDP
glFogfv PROC
    jmp qword ptr [gl_fwd + 792]
glFogfv ENDP
glFogi PROC
    jmp qword ptr [gl_fwd + 800]
glFogi ENDP
glFogiv PROC
    jmp qword ptr [gl_fwd + 808]
glFogiv ENDP
glFrontFace PROC
    jmp qword ptr [gl_fwd + 816]
glFrontFace ENDP
glFrustum PROC
    jmp qword ptr [gl_fwd + 824]
glFrustum ENDP
glGenLists PROC
    jmp qword ptr [gl_fwd + 832]
glGenLists ENDP
glGenTextures PROC
    jmp qword ptr [gl_fwd + 840]
glGenTextures ENDP
glGetBooleanv PROC
    jmp qword ptr [gl_fwd + 848]
glGetBooleanv ENDP
glGetClipPlane PROC
    jmp qword ptr [gl_fwd + 856]
glGetClipPlane ENDP
glGetDoublev PROC
    jmp qword ptr [gl_fwd + 864]
glGetDoublev ENDP
glGetError PROC
    jmp qword ptr [gl_fwd + 872]
glGetError ENDP
glGetFloatv PROC
    jmp qword ptr [gl_fwd + 880]
glGetFloatv ENDP
glGetIntegerv PROC
    jmp qword ptr [gl_fwd + 888]
glGetIntegerv ENDP
glGetLightfv PROC
    jmp qword ptr [gl_fwd + 896]
glGetLightfv ENDP
glGetLightiv PROC
    jmp qword ptr [gl_fwd + 904]
glGetLightiv ENDP
glGetMapdv PROC
    jmp qword ptr [gl_fwd + 912]
glGetMapdv ENDP
glGetMapfv PROC
    jmp qword ptr [gl_fwd + 920]
glGetMapfv ENDP
glGetMapiv PROC
    jmp qword ptr [gl_fwd + 928]
glGetMapiv ENDP
glGetMaterialfv PROC
    jmp qword ptr [gl_fwd + 936]
glGetMaterialfv ENDP
glGetMaterialiv PROC
    jmp qword ptr [gl_fwd + 944]
glGetMaterialiv ENDP
glGetPixelMapfv PROC
    jmp qword ptr [gl_fwd + 952]
glGetPixelMapfv ENDP
glGetPixelMapuiv PROC
    jmp qword ptr [gl_fwd + 960]
glGetPixelMapuiv ENDP
glGetPixelMapusv PROC
    jmp qword ptr [gl_fwd + 968]
glGetPixelMapusv ENDP
glGetPointerv PROC
    jmp qword ptr [gl_fwd + 976]
glGetPointerv ENDP
glGetPolygonStipple PROC
    jmp qword ptr [gl_fwd + 984]
glGetPolygonStipple ENDP
glGetString PROC
    jmp qword ptr [gl_fwd + 992]
glGetString ENDP
glGetTexEnvfv PROC
    jmp qword ptr [gl_fwd + 1000]
glGetTexEnvfv ENDP
glGetTexEnviv PROC
    jmp qword ptr [gl_fwd + 1008]
glGetTexEnviv ENDP
glGetTexGendv PROC
    jmp qword ptr [gl_fwd + 1016]
glGetTexGendv ENDP
glGetTexGenfv PROC
    jmp qword ptr [gl_fwd + 1024]
glGetTexGenfv ENDP
glGetTexGeniv PROC
    jmp qword ptr [gl_fwd + 1032]
glGetTexGeniv ENDP
glGetTexImage PROC
    jmp qword ptr [gl_fwd + 1040]
glGetTexImage ENDP
glGetTexLevelParameterfv PROC
    jmp qword ptr [gl_fwd + 1048]
glGetTexLevelParameterfv ENDP
glGetTexLevelParameteriv PROC
    jmp qword ptr [gl_fwd + 1056]
glGetTexLevelParameteriv ENDP
glGetTexParameterfv PROC
    jmp qword ptr [gl_fwd + 1064]
glGetTexParameterfv ENDP
glGetTexParameteriv PROC
    jmp qword ptr [gl_fwd + 1072]
glGetTexParameteriv ENDP
glHint PROC
    jmp qword ptr [gl_fwd + 1080]
glHint ENDP
glIndexMask PROC
    jmp qword ptr [gl_fwd + 1088]
glIndexMask ENDP
glIndexPointer PROC
    jmp qword ptr [gl_fwd + 1096]
glIndexPointer ENDP
glIndexd PROC
    jmp qword ptr [gl_fwd + 1104]
glIndexd ENDP
glIndexdv PROC
    jmp qword ptr [gl_fwd + 1112]
glIndexdv ENDP
glIndexf PROC
    jmp qword ptr [gl_fwd + 1120]
glIndexf ENDP
glIndexfv PROC
    jmp qword ptr [gl_fwd + 1128]
glIndexfv ENDP
glIndexi PROC
    jmp qword ptr [gl_fwd + 1136]
glIndexi ENDP
glIndexiv PROC
    jmp qword ptr [gl_fwd + 1144]
glIndexiv ENDP
glIndexs PROC
    jmp qword ptr [gl_fwd + 1152]
glIndexs ENDP
glIndexsv PROC
    jmp qword ptr [gl_fwd + 1160]
glIndexsv ENDP
glIndexub PROC
    jmp qword ptr [gl_fwd + 1168]
glIndexub ENDP
glIndexubv PROC
    jmp qword ptr [gl_fwd + 1176]
glIndexubv ENDP
glInitNames PROC
    jmp qword ptr [gl_fwd + 1184]
glInitNames ENDP
glInterleavedArrays PROC
    jmp qword ptr [gl_fwd + 1192]
glInterleavedArrays ENDP
glIsEnabled PROC
    jmp qword ptr [gl_fwd + 1200]
glIsEnabled ENDP
glIsList PROC
    jmp qword ptr [gl_fwd + 1208]
glIsList ENDP
glIsTexture PROC
    jmp qword ptr [gl_fwd + 1216]
glIsTexture ENDP
glLightModelf PROC
    jmp qword ptr [gl_fwd + 1224]
glLightModelf ENDP
glLightModelfv PROC
    jmp qword ptr [gl_fwd + 1232]
glLightModelfv ENDP
glLightModeli PROC
    jmp qword ptr [gl_fwd + 1240]
glLightModeli ENDP
glLightModeliv PROC
    jmp qword ptr [gl_fwd + 1248]
glLightModeliv ENDP
glLightf PROC
    jmp qword ptr [gl_fwd + 1256]
glLightf ENDP
glLightfv PROC
    jmp qword ptr [gl_fwd + 1264]
glLightfv ENDP
glLighti PROC
    jmp qword ptr [gl_fwd + 1272]
glLighti ENDP
glLightiv PROC
    jmp qword ptr [gl_fwd + 1280]
glLightiv ENDP
glLineStipple PROC
    jmp qword ptr [gl_fwd + 1288]
glLineStipple ENDP
glLineWidth PROC
    jmp qword ptr [gl_fwd + 1296]
glLineWidth ENDP
glListBase PROC
    jmp qword ptr [gl_fwd + 1304]
glListBase ENDP
glLoadIdentity PROC
    jmp qword ptr [gl_fwd + 1312]
glLoadIdentity ENDP
glLoadMatrixd PROC
    jmp qword ptr [gl_fwd + 1320]
glLoadMatrixd ENDP
glLoadMatrixf PROC
    jmp qword ptr [gl_fwd + 1328]
glLoadMatrixf ENDP
glLoadName PROC
    jmp qword ptr [gl_fwd + 1336]
glLoadName ENDP
glLogicOp PROC
    jmp qword ptr [gl_fwd + 1344]
glLogicOp ENDP
glMap1d PROC
    jmp qword ptr [gl_fwd + 1352]
glMap1d ENDP
glMap1f PROC
    jmp qword ptr [gl_fwd + 1360]
glMap1f ENDP
glMap2d PROC
    jmp qword ptr [gl_fwd + 1368]
glMap2d ENDP
glMap2f PROC
    jmp qword ptr [gl_fwd + 1376]
glMap2f ENDP
glMapGrid1d PROC
    jmp qword ptr [gl_fwd + 1384]
glMapGrid1d ENDP
glMapGrid1f PROC
    jmp qword ptr [gl_fwd + 1392]
glMapGrid1f ENDP
glMapGrid2d PROC
    jmp qword ptr [gl_fwd + 1400]
glMapGrid2d ENDP
glMapGrid2f PROC
    jmp qword ptr [gl_fwd + 1408]
glMapGrid2f ENDP
glMaterialf PROC
    jmp qword ptr [gl_fwd + 1416]
glMaterialf ENDP
glMaterialfv PROC
    jmp qword ptr [gl_fwd + 1424]
glMaterialfv ENDP
glMateriali PROC
    jmp qword ptr [gl_fwd + 1432]
glMateriali ENDP
glMaterialiv PROC
    jmp qword ptr [gl_fwd + 1440]
glMaterialiv ENDP
glMatrixMode PROC
    jmp qword ptr [gl_fwd + 1448]
glMatrixMode ENDP
glMultMatrixd PROC
    jmp qword ptr [gl_fwd + 1456]
glMultMatrixd ENDP
glMultMatrixf PROC
    jmp qword ptr [gl_fwd + 1464]
glMultMatrixf ENDP
glNewList PROC
    jmp qword ptr [gl_fwd + 1472]
glNewList ENDP
glNormal3b PROC
    jmp qword ptr [gl_fwd + 1480]
glNormal3b ENDP
glNormal3bv PROC
    jmp qword ptr [gl_fwd + 1488]
glNormal3bv ENDP
glNormal3d PROC
    jmp qword ptr [gl_fwd + 1496]
glNormal3d ENDP
glNormal3dv PROC
    jmp qword ptr [gl_fwd + 1504]
glNormal3dv ENDP
glNormal3f PROC
    jmp qword ptr [gl_fwd + 1512]
glNormal3f ENDP
glNormal3fv PROC
    jmp qword ptr [gl_fwd + 1520]
glNormal3fv ENDP
glNormal3i PROC
    jmp qword ptr [gl_fwd + 1528]
glNormal3i ENDP
glNormal3iv PROC
    jmp qword ptr [gl_fwd + 1536]
glNormal3iv ENDP
glNormal3s PROC
    jmp qword ptr [gl_fwd + 1544]
glNormal3s ENDP
glNormal3sv PROC
    jmp qword ptr [gl_fwd + 1552]
glNormal3sv ENDP
glNormalPointer PROC
    jmp qword ptr [gl_fwd + 1560]
glNormalPointer ENDP
glOrtho PROC
    jmp qword ptr [gl_fwd + 1568]
glOrtho ENDP
glPassThrough PROC
    jmp qword ptr [gl_fwd + 1576]
glPassThrough ENDP
glPixelMapfv PROC
    jmp qword ptr [gl_fwd + 1584]
glPixelMapfv ENDP
glPixelMapuiv PROC
    jmp qword ptr [gl_fwd + 1592]
glPixelMapuiv ENDP
glPixelMapusv PROC
    jmp qword ptr [gl_fwd + 1600]
glPixelMapusv ENDP
glPixelStoref PROC
    jmp qword ptr [gl_fwd + 1608]
glPixelStoref ENDP
glPixelStorei PROC
    jmp qword ptr [gl_fwd + 1616]
glPixelStorei ENDP
glPixelTransferf PROC
    jmp qword ptr [gl_fwd + 1624]
glPixelTransferf ENDP
glPixelTransferi PROC
    jmp qword ptr [gl_fwd + 1632]
glPixelTransferi ENDP
glPixelZoom PROC
    jmp qword ptr [gl_fwd + 1640]
glPixelZoom ENDP
glPointSize PROC
    jmp qword ptr [gl_fwd + 1648]
glPointSize ENDP
glPolygonMode PROC
    jmp qword ptr [gl_fwd + 1656]
glPolygonMode ENDP
glPolygonOffset PROC
    jmp qword ptr [gl_fwd + 1664]
glPolygonOffset ENDP
glPolygonStipple PROC
    jmp qword ptr [gl_fwd + 1672]
glPolygonStipple ENDP
glPopAttrib PROC
    jmp qword ptr [gl_fwd + 1680]
glPopAttrib ENDP
glPopClientAttrib PROC
    jmp qword ptr [gl_fwd + 1688]
glPopClientAttrib ENDP
glPopMatrix PROC
    jmp qword ptr [gl_fwd + 1696]
glPopMatrix ENDP
glPopName PROC
    jmp qword ptr [gl_fwd + 1704]
glPopName ENDP
glPrioritizeTextures PROC
    jmp qword ptr [gl_fwd + 1712]
glPrioritizeTextures ENDP
glPushAttrib PROC
    jmp qword ptr [gl_fwd + 1720]
glPushAttrib ENDP
glPushClientAttrib PROC
    jmp qword ptr [gl_fwd + 1728]
glPushClientAttrib ENDP
glPushMatrix PROC
    jmp qword ptr [gl_fwd + 1736]
glPushMatrix ENDP
glPushName PROC
    jmp qword ptr [gl_fwd + 1744]
glPushName ENDP
glRasterPos2d PROC
    jmp qword ptr [gl_fwd + 1752]
glRasterPos2d ENDP
glRasterPos2dv PROC
    jmp qword ptr [gl_fwd + 1760]
glRasterPos2dv ENDP
glRasterPos2f PROC
    jmp qword ptr [gl_fwd + 1768]
glRasterPos2f ENDP
glRasterPos2fv PROC
    jmp qword ptr [gl_fwd + 1776]
glRasterPos2fv ENDP
glRasterPos2i PROC
    jmp qword ptr [gl_fwd + 1784]
glRasterPos2i ENDP
glRasterPos2iv PROC
    jmp qword ptr [gl_fwd + 1792]
glRasterPos2iv ENDP
glRasterPos2s PROC
    jmp qword ptr [gl_fwd + 1800]
glRasterPos2s ENDP
glRasterPos2sv PROC
    jmp qword ptr [gl_fwd + 1808]
glRasterPos2sv ENDP
glRasterPos3d PROC
    jmp qword ptr [gl_fwd + 1816]
glRasterPos3d ENDP
glRasterPos3dv PROC
    jmp qword ptr [gl_fwd + 1824]
glRasterPos3dv ENDP
glRasterPos3f PROC
    jmp qword ptr [gl_fwd + 1832]
glRasterPos3f ENDP
glRasterPos3fv PROC
    jmp qword ptr [gl_fwd + 1840]
glRasterPos3fv ENDP
glRasterPos3i PROC
    jmp qword ptr [gl_fwd + 1848]
glRasterPos3i ENDP
glRasterPos3iv PROC
    jmp qword ptr [gl_fwd + 1856]
glRasterPos3iv ENDP
glRasterPos3s PROC
    jmp qword ptr [gl_fwd + 1864]
glRasterPos3s ENDP
glRasterPos3sv PROC
    jmp qword ptr [gl_fwd + 1872]
glRasterPos3sv ENDP
glRasterPos4d PROC
    jmp qword ptr [gl_fwd + 1880]
glRasterPos4d ENDP
glRasterPos4dv PROC
    jmp qword ptr [gl_fwd + 1888]
glRasterPos4dv ENDP
glRasterPos4f PROC
    jmp qword ptr [gl_fwd + 1896]
glRasterPos4f ENDP
glRasterPos4fv PROC
    jmp qword ptr [gl_fwd + 1904]
glRasterPos4fv ENDP
glRasterPos4i PROC
    jmp qword ptr [gl_fwd + 1912]
glRasterPos4i ENDP
glRasterPos4iv PROC
    jmp qword ptr [gl_fwd + 1920]
glRasterPos4iv ENDP
glRasterPos4s PROC
    jmp qword ptr [gl_fwd + 1928]
glRasterPos4s ENDP
glRasterPos4sv PROC
    jmp qword ptr [gl_fwd + 1936]
glRasterPos4sv ENDP
glReadBuffer PROC
    jmp qword ptr [gl_fwd + 1944]
glReadBuffer ENDP
glReadPixels PROC
    jmp qword ptr [gl_fwd + 1952]
glReadPixels ENDP
glRectd PROC
    jmp qword ptr [gl_fwd + 1960]
glRectd ENDP
glRectdv PROC
    jmp qword ptr [gl_fwd + 1968]
glRectdv ENDP
glRectf PROC
    jmp qword ptr [gl_fwd + 1976]
glRectf ENDP
glRectfv PROC
    jmp qword ptr [gl_fwd + 1984]
glRectfv ENDP
glRecti PROC
    jmp qword ptr [gl_fwd + 1992]
glRecti ENDP
glRectiv PROC
    jmp qword ptr [gl_fwd + 2000]
glRectiv ENDP
glRects PROC
    jmp qword ptr [gl_fwd + 2008]
glRects ENDP
glRectsv PROC
    jmp qword ptr [gl_fwd + 2016]
glRectsv ENDP
glRenderMode PROC
    jmp qword ptr [gl_fwd + 2024]
glRenderMode ENDP
glRotated PROC
    jmp qword ptr [gl_fwd + 2032]
glRotated ENDP
glRotatef PROC
    jmp qword ptr [gl_fwd + 2040]
glRotatef ENDP
glScaled PROC
    jmp qword ptr [gl_fwd + 2048]
glScaled ENDP
glScalef PROC
    jmp qword ptr [gl_fwd + 2056]
glScalef ENDP
glScissor PROC
    jmp qword ptr [gl_fwd + 2064]
glScissor ENDP
glSelectBuffer PROC
    jmp qword ptr [gl_fwd + 2072]
glSelectBuffer ENDP
glShadeModel PROC
    jmp qword ptr [gl_fwd + 2080]
glShadeModel ENDP
glStencilFunc PROC
    jmp qword ptr [gl_fwd + 2088]
glStencilFunc ENDP
glStencilMask PROC
    jmp qword ptr [gl_fwd + 2096]
glStencilMask ENDP
glStencilOp PROC
    jmp qword ptr [gl_fwd + 2104]
glStencilOp ENDP
glTexCoord1d PROC
    jmp qword ptr [gl_fwd + 2112]
glTexCoord1d ENDP
glTexCoord1dv PROC
    jmp qword ptr [gl_fwd + 2120]
glTexCoord1dv ENDP
glTexCoord1f PROC
    jmp qword ptr [gl_fwd + 2128]
glTexCoord1f ENDP
glTexCoord1fv PROC
    jmp qword ptr [gl_fwd + 2136]
glTexCoord1fv ENDP
glTexCoord1i PROC
    jmp qword ptr [gl_fwd + 2144]
glTexCoord1i ENDP
glTexCoord1iv PROC
    jmp qword ptr [gl_fwd + 2152]
glTexCoord1iv ENDP
glTexCoord1s PROC
    jmp qword ptr [gl_fwd + 2160]
glTexCoord1s ENDP
glTexCoord1sv PROC
    jmp qword ptr [gl_fwd + 2168]
glTexCoord1sv ENDP
glTexCoord2d PROC
    jmp qword ptr [gl_fwd + 2176]
glTexCoord2d ENDP
glTexCoord2dv PROC
    jmp qword ptr [gl_fwd + 2184]
glTexCoord2dv ENDP
glTexCoord2f PROC
    jmp qword ptr [gl_fwd + 2192]
glTexCoord2f ENDP
glTexCoord2fv PROC
    jmp qword ptr [gl_fwd + 2200]
glTexCoord2fv ENDP
glTexCoord2i PROC
    jmp qword ptr [gl_fwd + 2208]
glTexCoord2i ENDP
glTexCoord2iv PROC
    jmp qword ptr [gl_fwd + 2216]
glTexCoord2iv ENDP
glTexCoord2s PROC
    jmp qword ptr [gl_fwd + 2224]
glTexCoord2s ENDP
glTexCoord2sv PROC
    jmp qword ptr [gl_fwd + 2232]
glTexCoord2sv ENDP
glTexCoord3d PROC
    jmp qword ptr [gl_fwd + 2240]
glTexCoord3d ENDP
glTexCoord3dv PROC
    jmp qword ptr [gl_fwd + 2248]
glTexCoord3dv ENDP
glTexCoord3f PROC
    jmp qword ptr [gl_fwd + 2256]
glTexCoord3f ENDP
glTexCoord3fv PROC
    jmp qword ptr [gl_fwd + 2264]
glTexCoord3fv ENDP
glTexCoord3i PROC
    jmp qword ptr [gl_fwd + 2272]
glTexCoord3i ENDP
glTexCoord3iv PROC
    jmp qword ptr [gl_fwd + 2280]
glTexCoord3iv ENDP
glTexCoord3s PROC
    jmp qword ptr [gl_fwd + 2288]
glTexCoord3s ENDP
glTexCoord3sv PROC
    jmp qword ptr [gl_fwd + 2296]
glTexCoord3sv ENDP
glTexCoord4d PROC
    jmp qword ptr [gl_fwd + 2304]
glTexCoord4d ENDP
glTexCoord4dv PROC
    jmp qword ptr [gl_fwd + 2312]
glTexCoord4dv ENDP
glTexCoord4f PROC
    jmp qword ptr [gl_fwd + 2320]
glTexCoord4f ENDP
glTexCoord4fv PROC
    jmp qword ptr [gl_fwd + 2328]
glTexCoord4fv ENDP
glTexCoord4i PROC
    jmp qword ptr [gl_fwd + 2336]
glTexCoord4i ENDP
glTexCoord4iv PROC
    jmp qword ptr [gl_fwd + 2344]
glTexCoord4iv ENDP
glTexCoord4s PROC
    jmp qword ptr [gl_fwd + 2352]
glTexCoord4s ENDP
glTexCoord4sv PROC
    jmp qword ptr [gl_fwd + 2360]
glTexCoord4sv ENDP
glTexCoordPointer PROC
    jmp qword ptr [gl_fwd + 2368]
glTexCoordPointer ENDP
glTexEnvf PROC
    jmp qword ptr [gl_fwd + 2376]
glTexEnvf ENDP
glTexEnvfv PROC
    jmp qword ptr [gl_fwd + 2384]
glTexEnvfv ENDP
glTexEnvi PROC
    jmp qword ptr [gl_fwd + 2392]
glTexEnvi ENDP
glTexEnviv PROC
    jmp qword ptr [gl_fwd + 2400]
glTexEnviv ENDP
glTexGend PROC
    jmp qword ptr [gl_fwd + 2408]
glTexGend ENDP
glTexGendv PROC
    jmp qword ptr [gl_fwd + 2416]
glTexGendv ENDP
glTexGenf PROC
    jmp qword ptr [gl_fwd + 2424]
glTexGenf ENDP
glTexGenfv PROC
    jmp qword ptr [gl_fwd + 2432]
glTexGenfv ENDP
glTexGeni PROC
    jmp qword ptr [gl_fwd + 2440]
glTexGeni ENDP
glTexGeniv PROC
    jmp qword ptr [gl_fwd + 2448]
glTexGeniv ENDP
glTexImage1D PROC
    jmp qword ptr [gl_fwd + 2456]
glTexImage1D ENDP
glTexImage2D PROC
    jmp qword ptr [gl_fwd + 2464]
glTexImage2D ENDP
glTexParameterf PROC
    jmp qword ptr [gl_fwd + 2472]
glTexParameterf ENDP
glTexParameterfv PROC
    jmp qword ptr [gl_fwd + 2480]
glTexParameterfv ENDP
glTexParameteri PROC
    jmp qword ptr [gl_fwd + 2488]
glTexParameteri ENDP
glTexParameteriv PROC
    jmp qword ptr [gl_fwd + 2496]
glTexParameteriv ENDP
glTexSubImage1D PROC
    jmp qword ptr [gl_fwd + 2504]
glTexSubImage1D ENDP
glTexSubImage2D PROC
    jmp qword ptr [gl_fwd + 2512]
glTexSubImage2D ENDP
glTranslated PROC
    jmp qword ptr [gl_fwd + 2520]
glTranslated ENDP
glTranslatef PROC
    jmp qword ptr [gl_fwd + 2528]
glTranslatef ENDP
glVertex2d PROC
    jmp qword ptr [gl_fwd + 2536]
glVertex2d ENDP
glVertex2dv PROC
    jmp qword ptr [gl_fwd + 2544]
glVertex2dv ENDP
glVertex2f PROC
    jmp qword ptr [gl_fwd + 2552]
glVertex2f ENDP
glVertex2fv PROC
    jmp qword ptr [gl_fwd + 2560]
glVertex2fv ENDP
glVertex2i PROC
    jmp qword ptr [gl_fwd + 2568]
glVertex2i ENDP
glVertex2iv PROC
    jmp qword ptr [gl_fwd + 2576]
glVertex2iv ENDP
glVertex2s PROC
    jmp qword ptr [gl_fwd + 2584]
glVertex2s ENDP
glVertex2sv PROC
    jmp qword ptr [gl_fwd + 2592]
glVertex2sv ENDP
glVertex3d PROC
    jmp qword ptr [gl_fwd + 2600]
glVertex3d ENDP
glVertex3dv PROC
    jmp qword ptr [gl_fwd + 2608]
glVertex3dv ENDP
glVertex3f PROC
    jmp qword ptr [gl_fwd + 2616]
glVertex3f ENDP
glVertex3fv PROC
    jmp qword ptr [gl_fwd + 2624]
glVertex3fv ENDP
glVertex3i PROC
    jmp qword ptr [gl_fwd + 2632]
glVertex3i ENDP
glVertex3iv PROC
    jmp qword ptr [gl_fwd + 2640]
glVertex3iv ENDP
glVertex3s PROC
    jmp qword ptr [gl_fwd + 2648]
glVertex3s ENDP
glVertex3sv PROC
    jmp qword ptr [gl_fwd + 2656]
glVertex3sv ENDP
glVertex4d PROC
    jmp qword ptr [gl_fwd + 2664]
glVertex4d ENDP
glVertex4dv PROC
    jmp qword ptr [gl_fwd + 2672]
glVertex4dv ENDP
glVertex4f PROC
    jmp qword ptr [gl_fwd + 2680]
glVertex4f ENDP
glVertex4fv PROC
    jmp qword ptr [gl_fwd + 2688]
glVertex4fv ENDP
glVertex4i PROC
    jmp qword ptr [gl_fwd + 2696]
glVertex4i ENDP
glVertex4iv PROC
    jmp qword ptr [gl_fwd + 2704]
glVertex4iv ENDP
glVertex4s PROC
    jmp qword ptr [gl_fwd + 2712]
glVertex4s ENDP
glVertex4sv PROC
    jmp qword ptr [gl_fwd + 2720]
glVertex4sv ENDP
glVertexPointer PROC
    jmp qword ptr [gl_fwd + 2728]
glVertexPointer ENDP
glViewport PROC
    jmp qword ptr [gl_fwd + 2736]
glViewport ENDP
wglChoosePixelFormat PROC
    jmp qword ptr [gl_fwd + 2744]
wglChoosePixelFormat ENDP
wglCopyContext PROC
    jmp qword ptr [gl_fwd + 2752]
wglCopyContext ENDP
wglCreateLayerContext PROC
    jmp qword ptr [gl_fwd + 2760]
wglCreateLayerContext ENDP
wglDescribeLayerPlane PROC
    jmp qword ptr [gl_fwd + 2768]
wglDescribeLayerPlane ENDP
wglDescribePixelFormat PROC
    jmp qword ptr [gl_fwd + 2776]
wglDescribePixelFormat ENDP
wglGetDefaultProcAddress PROC
    jmp qword ptr [gl_fwd + 2784]
wglGetDefaultProcAddress ENDP
wglGetLayerPaletteEntries PROC
    jmp qword ptr [gl_fwd + 2792]
wglGetLayerPaletteEntries ENDP
wglGetPixelFormat PROC
    jmp qword ptr [gl_fwd + 2800]
wglGetPixelFormat ENDP
wglRealizeLayerPalette PROC
    jmp qword ptr [gl_fwd + 2808]
wglRealizeLayerPalette ENDP
wglSetLayerPaletteEntries PROC
    jmp qword ptr [gl_fwd + 2816]
wglSetLayerPaletteEntries ENDP
wglSetPixelFormat PROC
    jmp qword ptr [gl_fwd + 2824]
wglSetPixelFormat ENDP
wglShareLists PROC
    jmp qword ptr [gl_fwd + 2832]
wglShareLists ENDP
wglSwapBuffers PROC
    jmp qword ptr [gl_fwd + 2840]
wglSwapBuffers ENDP
wglSwapLayerBuffers PROC
    jmp qword ptr [gl_fwd + 2848]
wglSwapLayerBuffers ENDP
wglSwapMultipleBuffers PROC
    jmp qword ptr [gl_fwd + 2856]
wglSwapMultipleBuffers ENDP
wglUseFontBitmapsA PROC
    jmp qword ptr [gl_fwd + 2864]
wglUseFontBitmapsA ENDP
wglUseFontBitmapsW PROC
    jmp qword ptr [gl_fwd + 2872]
wglUseFontBitmapsW ENDP
wglUseFontOutlinesA PROC
    jmp qword ptr [gl_fwd + 2880]
wglUseFontOutlinesA ENDP
wglUseFontOutlinesW PROC
    jmp qword ptr [gl_fwd + 2888]
wglUseFontOutlinesW ENDP
END
