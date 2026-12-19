$mysql = Start-Process -FilePath 'd:\WebServer\mysql\bin\mysqld.exe' -ArgumentList '--defaults-file=d:\WebServer\mysql\my.ini' -PassThru
$env:PHP_FCGI_MAX_REQUESTS = '0'
$php = Start-Process -FilePath 'd:\WebServer\php\php-cgi.exe' -ArgumentList '-b 127.0.0.1:9000' -WorkingDirectory 'd:\WebServer\php' -PassThru
$nginx = Start-Process -FilePath 'd:\WebServer\nginx\nginx.exe' -WorkingDirectory 'd:\WebServer\nginx' -PassThru

Start-Sleep -Seconds 4

$resp = Invoke-WebRequest -Uri 'http://127.0.0.1/' -UseBasicParsing -TimeoutSec 5
Write-Host "HTTP_STATUS: $($resp.StatusCode)"
Write-Host "PAMPAM_HEADER: $($resp.Content -match 'Pampam Server')"
Write-Host "MYSQL_CONNECTED: $($resp.Content -match 'Connected')"

& 'd:\WebServer\nginx\nginx.exe' -s stop -p 'd:\WebServer\nginx'
& 'd:\WebServer\mysql\bin\mysqladmin.exe' -u root shutdown
Stop-Process -Id $php.Id -Force
Write-Host "STACK_TEST_COMPLETE"
