package app.lianji.community;

import android.app.Activity;
import android.content.Intent;
import android.net.Uri;
import android.os.Bundle;
import android.os.Build;
import android.view.*;
import android.webkit.*;
import android.widget.*;
import java.io.*;
import java.nio.charset.StandardCharsets;
import java.time.LocalDate;

public final class MainActivity extends Activity {
    private WebView page;
    private String pending;
    private ValueCallback<Uri[]> picker;
    private static final int EXPORT = 23, IMPORT = 24;
    private void toast(String message) {
        Toast.makeText(this,message,Toast.LENGTH_SHORT).show();
    }
    public final class Files {
        @JavascriptInterface public void openIssue(String url) {
            if (url == null || url.length() > 7400 ||
                !url.matches("https://github[.]com/[A-Za-z0-9-]{1,39}/[A-Za-z0-9_.-]{1,100}/issues/new[?]title=[A-Za-z0-9._~%+-]+&body=[A-Za-z0-9._~%+-]+")) {
                runOnUiThread(() -> toast("反馈内容过长或链接无效，请复制后手动提交"));
                return;
            }
            runOnUiThread(() -> {
                try {
                    startActivity(new Intent(Intent.ACTION_VIEW, Uri.parse(url))
                        .addCategory(Intent.CATEGORY_BROWSABLE));
                } catch (RuntimeException ex) {
                    toast("无法打开 GitHub，请复制反馈后发送");
                }
            });
        }
        @JavascriptInterface public void shareFeedback(String text) {
            if (text == null || text.trim().isEmpty()) return;
            if (text.length() > 3000) {
                runOnUiThread(() -> toast("反馈内容过长，请精简后再试"));
                return;
            }
            runOnUiThread(() -> {
                Intent share = new Intent(Intent.ACTION_SEND).setType("text/plain")
                    .putExtra(Intent.EXTRA_TEXT, text);
                try {
                    startActivity(Intent.createChooser(share, "选择应用，将反馈发给开发者"));
                } catch (RuntimeException ex) {
                    toast("无法打开分享菜单，请复制反馈后发送");
                }
            });
        }
        @JavascriptInterface public void copyFeedback(String text) {
            if (text == null || text.trim().isEmpty()) return;
            if (text.length() > 3000) {
                runOnUiThread(() -> toast("反馈内容过长，请精简后再试"));
                return;
            }
            runOnUiThread(() -> {
                try {
                    android.content.ClipboardManager clipboard =
                        (android.content.ClipboardManager)getSystemService(CLIPBOARD_SERVICE);
                    clipboard.setPrimaryClip(android.content.ClipData.newPlainText("练迹反馈", text));
                    if (Build.VERSION.SDK_INT < 33) toast("已复制，请粘贴给开发者");
                } catch (RuntimeException ex) {
                    toast("复制失败，请长按预览文字手动复制");
                }
            });
        }
        @JavascriptInterface public void keepAwake(boolean on) {
            runOnUiThread(() -> {
                if (on) getWindow().addFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON);
                else getWindow().clearFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON);
            });
        }
        @JavascriptInterface public void buzz() {
            android.os.Vibrator motor = (android.os.Vibrator)getSystemService(VIBRATOR_SERVICE);
            if (motor != null && motor.hasVibrator()) {
                motor.vibrate(android.os.VibrationEffect.createOneShot(220, android.os.VibrationEffect.DEFAULT_AMPLITUDE));
            }
        }
        private File pendingFile() {
            return new File(getCacheDir(), "pending_export.json");
        }
        @JavascriptInterface public void exportData(String text) {
            runOnUiThread(() -> {
                if (pending != null) return;
                pending = text;
                if (text != null) {
                    try (FileOutputStream fos = new FileOutputStream(pendingFile())) {
                        fos.write(text.getBytes(StandardCharsets.UTF_8));
                    } catch (IOException | RuntimeException ignored) {}
                }
                try {
                    Intent i = new Intent(Intent.ACTION_CREATE_DOCUMENT)
                        .addCategory(Intent.CATEGORY_OPENABLE)
                        .setType("application/json")
                        .putExtra(Intent.EXTRA_TITLE, "练迹-日记-" + LocalDate.now() + ".json");
                    startActivityForResult(i,EXPORT);
                } catch (RuntimeException e) {
                    pending=null;
                    pendingFile().delete();
                    toast("未能打开系统文件选择器");
                }
            });
        }
    }
    @Override public void onCreate(Bundle state) {
        super.onCreate(state);
        Window w=getWindow();
        w.setStatusBarColor(0xff10151e);
        w.setNavigationBarColor(0xff10151e);
        FrameLayout root=new FrameLayout(this);
        root.setBackgroundColor(0xff10151e);
        if (Build.VERSION.SDK_INT >= 35) {
            root.setOnApplyWindowInsetsListener((v,insets) -> {
                android.graphics.Insets pad=insets.getInsets(WindowInsets.Type.systemBars() | WindowInsets.Type.displayCutout() | WindowInsets.Type.ime());
                v.setPadding(pad.left,pad.top,pad.right,pad.bottom);
                return WindowInsets.CONSUMED;
            });
        }
        page=new WebView(this);
        page.setBackgroundColor(0xff10151e);
        if(Build.VERSION.SDK_INT>=29)page.setForceDarkAllowed(false);
        root.addView(page);
        setContentView(root);
        WebSettings settings=page.getSettings();
        settings.setJavaScriptEnabled(true);
        settings.setDomStorageEnabled(true);
        settings.setAllowFileAccess(false);
        settings.setAllowContentAccess(false);
        settings.setBlockNetworkLoads(true);
        page.addJavascriptInterface(new Files(),"Lianji");
        page.setWebViewClient(new WebViewClient(){
            @Override public boolean shouldOverrideUrlLoading(WebView v, WebResourceRequest r) {return true;}
            @Override public WebResourceResponse shouldInterceptRequest(WebView v,WebResourceRequest r) {
                return new WebResourceResponse("text/plain","utf-8",new ByteArrayInputStream(new byte[0]));
            }
        });
        page.setWebChromeClient(new WebChromeClient(){
            @Override public boolean onShowFileChooser(WebView view,ValueCallback<Uri[]> cb,FileChooserParams p) {
                if(picker!=null)picker.onReceiveValue(null);
                picker=cb;
                try {
                    startActivityForResult(new Intent(Intent.ACTION_OPEN_DOCUMENT)
                        .addCategory(Intent.CATEGORY_OPENABLE).setType(
                            p.getAcceptTypes().length>0 && p.getAcceptTypes()[0].startsWith("image/") ? "image/*" : "*/*"),IMPORT);
                } catch (RuntimeException e) {
                    picker=null;
                    cb.onReceiveValue(null);
                    toast("无法选择文件");
                }
                return true;
            }
        });
        try(InputStream in=getAssets().open("index.html");ByteArrayOutputStream bytes=new ByteArrayOutputStream()){
            byte[] buf=new byte[8192]; int n;
            while((n=in.read(buf))!=-1)bytes.write(buf,0,n);
            page.loadDataWithBaseURL("https://community.lianji.invalid/",bytes.toString("UTF-8"),"text/html","UTF-8",null);
        } catch(IOException ex){toast("未能读取应用页面");}
    }
    @Override protected void onActivityResult(int request,int result,Intent data) {
        super.onActivityResult(request,result,data);
        Uri uri=result==RESULT_OK && data!=null ? data.getData() : null;
        if(uri!=null && !"content".equals(uri.getScheme()))uri=null;
        if(request==IMPORT && picker!=null){
            picker.onReceiveValue(uri==null?null:new Uri[]{uri});picker=null;
        } else if(request==EXPORT){
            File cacheFile=new File(getCacheDir(),"pending_export.json");
            String text=pending;pending=null;
            try {
                if(uri==null)return;
                if(text==null && cacheFile.isFile()){
                    try(FileInputStream fis=new FileInputStream(cacheFile);ByteArrayOutputStream bos=new ByteArrayOutputStream()){
                        byte[] buf=new byte[8192]; int n;
                        while((n=fis.read(buf))!=-1)bos.write(buf,0,n);
                        text=bos.toString("UTF-8");
                    } catch(IOException|RuntimeException ignored){}
                }
                if(text==null){toast("请重新导出备份");return;}
                try(OutputStream stream=getContentResolver().openOutputStream(uri,"wt")){
                    if(stream==null)throw new IOException();
                    stream.write(text.getBytes(StandardCharsets.UTF_8));
                } catch(IOException|RuntimeException ex){toast("导出失败，请重试");return;}
                toast("已导出练迹备份");
                if(page!=null)page.evaluateJavascript("typeof markBackupDone==='function' && markBackupDone()",null);
            } finally {
                if(cacheFile.exists())cacheFile.delete();
            }
        }
    }
    @Override public void onBackPressed(){
        page.evaluateJavascript("typeof handleBack==='function' && handleBack()",result->{
            if(!"true".equals(result))moveTaskToBack(true);
        });
    }
    @Override protected void onDestroy(){
        if(picker!=null)picker.onReceiveValue(null);
        page.destroy();super.onDestroy();
    }
}
