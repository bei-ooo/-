using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public class UIHandler : MonoBehaviour
{
    public static UIHandler instance { get; private set; }

    public float displayTime = 4.0f;

    private VisualElement m_Healthbar;
    private VisualElement m_DialogWindow;
    private float m_TimerDisplay;

    private void Awake()
    {
        instance = this;
    }

    void Start()
    {
        UIDocument uiDocument = GetComponent<UIDocument>();

        // 没有 UIDocument 或者界面里没有对应的元素时，不要报错，也不要中断调用方
        if (uiDocument != null && uiDocument.rootVisualElement != null)
        {
            m_Healthbar = uiDocument.rootVisualElement.Q<VisualElement>("Healthbar");
            m_DialogWindow = uiDocument.rootVisualElement.Q<VisualElement>("DialogWindow");
        }

        if (m_DialogWindow != null)
        {
            m_DialogWindow.style.display = DisplayStyle.None;
        }

        m_TimerDisplay = -1.0f;

        SetHealthValue(1.0f);
    }

    private void Update()
    {
        if (m_TimerDisplay > 0)
        {
            m_TimerDisplay -= Time.deltaTime;
            if (m_TimerDisplay < 0 && m_DialogWindow != null)
            {
                m_DialogWindow.style.display = DisplayStyle.None;
            }
        }
    }

    public void DisplayDialog()
    {
        if (m_DialogWindow == null)
        {
            return;
        }

        m_DialogWindow.style.display = DisplayStyle.Flex;
        m_TimerDisplay = displayTime;
    }

    public void SetHealthValue(float percentage)
    {
        // m_Healthbar 找不到时直接跳过，避免空引用把扣血 / 拾取流程打断
        if (m_Healthbar == null)
        {
            return;
        }

        m_Healthbar.style.width = Length.Percent(100 * Mathf.Clamp01(percentage));
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }
    }
}