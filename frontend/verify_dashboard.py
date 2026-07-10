import os
from playwright.sync_api import sync_playwright, expect

def test_saas_dashboard():
    os.makedirs("/home/jules/verification", exist_ok=True)

    with sync_playwright() as p:
        browser = p.chromium.launch(headless=True)
        page = browser.new_page()

        # Navigate to the dashboard
        print("Navigating to http://127.0.0.1:4200 ...")
        page.goto("http://127.0.0.1:4200")

        # Wait for content to render
        page.wait_for_timeout(2000)

        # Take a screenshot of the main layout
        screenshot_path = "/home/jules/verification/verification.png"
        page.screenshot(path=screenshot_path, full_page=True)
        print(f"Screenshot successfully captured at {screenshot_path}")

        browser.close()

if __name__ == "__main__":
    test_saas_dashboard()
